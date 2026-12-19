namespace FinChat.Application.Services;

using FinChat.Application.Dtos.BankConnections;
using FinChat.Application.Interfaces;
using FinChat.Domain.Entities;
using FinChat.Domain.Exceptions;
using FinChat.Domain.Interfaces;

public class BankConnectionService : IBankConnectionService
{
    private readonly IBankConnectionRepository _repository;
    private readonly IPluggyClient _pluggyClient;
    private readonly TimeProvider _timeProvider;

    public BankConnectionService(IBankConnectionRepository repository, IPluggyClient pluggyClient, TimeProvider timeProvider)
    {
        _repository = repository;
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

        var connection = BankConnection.Create(item.Id, item.ConnectorName, item.Status);
        foreach (var account in accounts)
            connection.Accounts.Add(BankAccount.Create(connection.Id, account.Id, account.Type, account.Name, account.Balance));

        connection.UpdateStatus(item.Status, _timeProvider.GetUtcNow().UtcDateTime);

        await _repository.AddAsync(connection, ct);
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

        foreach (var account in accounts)
        {
            var existingAccount = connection.Accounts.FirstOrDefault(a => a.PluggyAccountId == account.Id);
            if (existingAccount is not null)
                existingAccount.UpdateBalance(account.Balance);
            else
                connection.Accounts.Add(BankAccount.Create(connection.Id, account.Id, account.Type, account.Name, account.Balance));
        }

        connection.UpdateStatus(item.Status, _timeProvider.GetUtcNow().UtcDateTime);

        await _repository.UpdateAsync(connection, ct);
        return MapToResponse(connection);
    }

    private static BankConnectionResponse MapToResponse(BankConnection connection)
        => new(
            connection.Id,
            connection.BankName,
            connection.Status,
            connection.LastSyncAt,
            connection.Accounts.Select(a => new BankAccountResponse(a.Id, a.Type, a.Name, a.Balance)).ToList());
}
