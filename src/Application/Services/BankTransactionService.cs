namespace FinChat.Application.Services;

using FinChat.Application.Dtos.BankTransactions;
using FinChat.Application.Interfaces;
using FinChat.Domain.Entities;
using FinChat.Domain.Interfaces;
using FinChat.Domain.ValueObjects;

public class BankTransactionService : IBankTransactionService
{
    private readonly IBankTransactionRepository _repository;

    public BankTransactionService(IBankTransactionRepository repository)
    {
        _repository = repository;
    }

    public async Task<BankStatementResponse> GetByMonthAsync(int year, int month, CancellationToken ct = default)
    {
        var period = YearMonth.Create(year, month);
        var transactions = await _repository.GetByPeriodAsync(period.StartUtc, period.EndUtc, ct);
        var firstDate = await _repository.GetFirstDateAsync(ct);

        // null < data e sempre false, entao sem historico o saldo tambem fica null
        decimal? openingBalance = firstDate < period.EndUtc
            ? await _repository.GetBalanceBeforeAsync(period.StartUtc, ct)
            : null;

        return new BankStatementResponse(openingBalance, transactions.Select(MapToResponse).ToList());
    }

    private static BankTransactionResponse MapToResponse(BankTransaction t)
        => new(
            t.Id,
            t.BankAccountId,
            t.BankAccount.Name,
            t.Description,
            t.Amount,
            t.Type == BankTransactionType.Credit ? "CREDIT" : "DEBIT",
            t.IsPending,
            t.Date,
            t.PaymentMethod,
            t.CounterpartyName,
            t.IsRdb);
}
