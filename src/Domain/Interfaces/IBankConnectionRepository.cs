namespace FinChat.Domain.Interfaces;

using FinChat.Domain.Entities;

public interface IBankConnectionRepository
{
    Task<BankConnection?> GetCurrentAsync(CancellationToken cancellationToken = default);
    Task<BankConnection?> GetByPluggyItemIdAsync(string pluggyItemId, CancellationToken cancellationToken = default);
    Task AddAsync(BankConnection connection, CancellationToken cancellationToken = default);
    Task UpdateAsync(BankConnection connection, CancellationToken cancellationToken = default);
}
