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

    public async Task<List<BankTransactionResponse>> GetByMonthAsync(int year, int month, CancellationToken ct = default)
    {
        var period = YearMonth.Create(year, month);
        var transactions = await _repository.GetByPeriodAsync(period.StartUtc, period.EndUtc, ct);
        return transactions.Select(MapToResponse).ToList();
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
            t.CounterpartyName);
}
