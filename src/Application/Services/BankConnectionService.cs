namespace FinChat.Application.Services;

using FinChat.Application.Dtos.BankConnections;
using FinChat.Application.Dtos.Pluggy;
using FinChat.Application.Interfaces;
using FinChat.Domain.Entities;
using FinChat.Domain.Exceptions;
using FinChat.Domain.Interfaces;

public class BankConnectionService : IBankConnectionService
{
    // historico maximo que a Pluggy oferece. A janela inteira e relida a cada sync porque
    // transacoes novas podem chegar com data passada
    private const int HistoryMonths = 12;

    private static readonly TimeZoneInfo BrazilTimeZone = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    private readonly IBankConnectionRepository _repository;
    private readonly IBankTransactionRepository _transactionRepository;
    private readonly IPluggyClient _pluggyClient;
    private readonly TimeProvider _timeProvider;

    public BankConnectionService(
        IBankConnectionRepository repository,
        IBankTransactionRepository transactionRepository,
        IPluggyClient pluggyClient,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _transactionRepository = transactionRepository;
        _pluggyClient = pluggyClient;
        _timeProvider = timeProvider;
    }

    public async Task<ConnectTokenResponse> CreateConnectTokenAsync(CancellationToken ct = default)
    {
        var token = await _pluggyClient.CreateConnectTokenAsync(ct);
        return new ConnectTokenResponse(token);
    }

    public async Task<BankConnectionResponse> ConnectAsync(CreateBankConnectionRequest request, CancellationToken ct = default)
    {
        var existing = await _repository.GetByPluggyItemIdAsync(request.PluggyItemId, ct);
        if (existing is not null)
            return await SyncExistingAsync(existing, ct);

        var item = await _pluggyClient.GetItemAsync(request.PluggyItemId, ct);
        var accounts = await _pluggyClient.GetAccountsAsync(request.PluggyItemId, ct);
        var dateFrom = HistoryStart();
        var transactions = await FetchTransactionsAsync(accounts, dateFrom, ct);
        var investments = await _pluggyClient.GetInvestmentsAsync(request.PluggyItemId, ct);

        var connection = BankConnection.Create(item.Id, item.ConnectorName, item.Status);
        foreach (var account in accounts)
            connection.Accounts.Add(BankAccount.Create(connection.Id, account.Id, account.Type, account.Name, account.Balance));

        connection.UpdateStatus(item.Status, _timeProvider.GetUtcNow().UtcDateTime);
        UpdateTotalInvested(connection, investments);

        await _repository.AddAsync(connection, ct);
        await SaveTransactionsAsync(connection, transactions, dateFrom, ct);
        return MapToResponse(connection);
    }

    public async Task<BankConnectionResponse> GetCurrentAsync(CancellationToken ct = default)
    {
        var connection = await _repository.GetCurrentAsync(ct)
            ?? throw new DomainException("Nenhuma conexao bancaria encontrada", 404);

        return MapToResponse(connection);
    }

    public async Task<BankConnectionResponse> SyncAsync(CancellationToken ct = default)
    {
        var connection = await _repository.GetCurrentAsync(ct)
            ?? throw new DomainException("Nenhuma conexao bancaria encontrada", 404);

        return await SyncExistingAsync(connection, ct);
    }

    private async Task<BankConnectionResponse> SyncExistingAsync(BankConnection connection, CancellationToken ct)
    {
        var item = await _pluggyClient.GetItemAsync(connection.PluggyItemId, ct);
        var accounts = await _pluggyClient.GetAccountsAsync(connection.PluggyItemId, ct);
        var dateFrom = HistoryStart();
        var transactions = await FetchTransactionsAsync(accounts, dateFrom, ct);
        var investments = await _pluggyClient.GetInvestmentsAsync(connection.PluggyItemId, ct);

        foreach (var account in accounts)
        {
            var existingAccount = connection.Accounts.FirstOrDefault(a => a.PluggyAccountId == account.Id);
            if (existingAccount is not null)
                existingAccount.UpdateBalance(account.Balance);
            else
                connection.Accounts.Add(BankAccount.Create(connection.Id, account.Id, account.Type, account.Name, account.Balance));
        }

        connection.UpdateStatus(item.Status, _timeProvider.GetUtcNow().UtcDateTime);
        UpdateTotalInvested(connection, investments);

        await _repository.UpdateAsync(connection, ct);
        await SaveTransactionsAsync(connection, transactions, dateFrom, ct);
        return MapToResponse(connection);
    }

    // soma o saldo que o banco informa para cada CDB ainda aplicado
    private static void UpdateTotalInvested(BankConnection connection, List<PluggyInvestmentDto> investments)
    {
        // com o consentimento expirado a Pluggy devolve lista vazia; nao zerar o total nesse caso
        if (investments.Count == 0)
            return;

        connection.UpdateTotalInvested(investments
            .Where(i => IsEqual(i.Type, "FIXED_INCOME") && IsEqual(i.Subtype, "CDB") && !IsEqual(i.Status, "TOTAL_WITHDRAWAL"))
            .DistinctBy(i => i.Id)
            .Sum(i => i.NetBalance));
    }

    private static bool IsEqual(string? value, string expected)
        => string.Equals(value, expected, StringComparison.OrdinalIgnoreCase);

    private DateOnly HistoryStart()
        => DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime).AddMonths(-HistoryMonths);

    // Busca tudo antes de gravar qualquer coisa: se a Pluggy falhar, nada fica pela metade.
    // Cartoes (type "CREDIT") ficam de fora do extrato.
    private async Task<Dictionary<string, List<PluggyTransactionDto>>> FetchTransactionsAsync(
        List<PluggyAccountDto> accounts, DateOnly dateFrom, CancellationToken ct)
    {
        var result = new Dictionary<string, List<PluggyTransactionDto>>();
        foreach (var account in accounts.Where(a => !a.Type.Equals("CREDIT", StringComparison.OrdinalIgnoreCase)))
            result[account.Id] = await _pluggyClient.GetTransactionsAsync(account.Id, dateFrom, ct);

        return result;
    }

    private async Task SaveTransactionsAsync(
        BankConnection connection,
        Dictionary<string, List<PluggyTransactionDto>> transactionsByAccount,
        DateOnly dateFrom,
        CancellationToken ct)
    {
        var windowStart = dateFrom.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var toAdd = new List<BankTransaction>();
        var toRemove = new List<BankTransaction>();

        foreach (var (pluggyAccountId, fetched) in transactionsByAccount)
        {
            // com o consentimento expirado a Pluggy devolve lista vazia; nao apagar o historico nesse caso
            if (fetched.Count == 0)
                continue;

            var account = connection.Accounts.First(a => a.PluggyAccountId == pluggyAccountId);
            var existing = (await _transactionRepository.GetTrackedByAccountAsync(account.Id, ct))
                .ToDictionary(t => t.PluggyTransactionId);

            // lancamentos de valor zero sao so informativos
            var incoming = fetched.Where(t => t.Amount != 0).DistinctBy(t => t.Id).ToList();
            foreach (var item in incoming)
            {
                // a direcao vem de Type; o sinal de Amount varia conforme o tipo de conta
                var amount = Math.Abs(item.Amount);
                var type = item.Type.Equals("CREDIT", StringComparison.OrdinalIgnoreCase)
                    ? BankTransactionType.Credit
                    : BankTransactionType.Debit;
                var isPending = item.Status.Equals("PENDING", StringComparison.OrdinalIgnoreCase);
                var date = ToBrazilianDay(item.Date);
                var counterparty = type == BankTransactionType.Credit ? item.PayerName : item.ReceiverName;

                if (existing.TryGetValue(item.Id, out var current))
                    current.Update(item.Description, amount, type, isPending, date, item.Date, item.PaymentMethod, counterparty);
                else
                    toAdd.Add(BankTransaction.Create(
                        account.Id, item.Id, item.Description, amount, type, isPending, date, item.Date, item.PaymentMethod, counterparty));
            }

            // sumiu da Pluggy dentro da janela consultada. ">" e nao ">=": o dia do limite pode
            // vir incompleto por causa do fuso
            var incomingIds = incoming.Select(t => t.Id).ToHashSet();
            toRemove.AddRange(existing.Values.Where(t => t.Date > windowStart && !incomingIds.Contains(t.PluggyTransactionId)));
        }

        await _transactionRepository.SaveSyncAsync(toAdd, toRemove, ct);
    }

    // Meia-noite UTC exata indica uma data sem horario, que ja e o dia correto; com horario,
    // o dia e o do fuso brasileiro. O resultado e gravado como meia-noite UTC.
    private static DateTime ToBrazilianDay(DateTime utc)
    {
        var day = utc.TimeOfDay == TimeSpan.Zero ? utc : TimeZoneInfo.ConvertTimeFromUtc(utc, BrazilTimeZone);
        return DateTime.SpecifyKind(day.Date, DateTimeKind.Utc);
    }

    private static BankConnectionResponse MapToResponse(BankConnection connection)
        => new(
            connection.Id,
            connection.BankName,
            connection.Status,
            connection.LastSyncAt,
            connection.Accounts.Select(a => new BankAccountResponse(a.Id, a.Type, a.Name, a.Balance)).ToList(),
            connection.TotalInvested);
}
