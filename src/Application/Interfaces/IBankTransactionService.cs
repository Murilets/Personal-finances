namespace FinChat.Application.Interfaces;

using FinChat.Application.Dtos.BankTransactions;

public interface IBankTransactionService
{
    Task<BankStatementResponse> GetByMonthAsync(int year, int month, CancellationToken ct = default);
}
