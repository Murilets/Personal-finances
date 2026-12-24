namespace FinChat.Application.Interfaces;

using FinChat.Application.Dtos.BankTransactions;

public interface IBankTransactionService
{
    Task<List<BankTransactionResponse>> GetByMonthAsync(int year, int month, CancellationToken ct = default);
}
