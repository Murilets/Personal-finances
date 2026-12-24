namespace FinChat.Domain.Interfaces;

using FinChat.Domain.Entities;

public interface IBankTransactionRepository
{
    // intervalo semiaberto [startUtc, endUtc)
    Task<List<BankTransaction>> GetByPeriodAsync(DateTime startUtc, DateTime endUtc, CancellationToken cancellationToken = default);

    // entidades rastreadas: alteracoes nelas sao gravadas por SaveSyncAsync
    Task<List<BankTransaction>> GetTrackedByAccountAsync(Guid bankAccountId, CancellationToken cancellationToken = default);
    Task SaveSyncAsync(IEnumerable<BankTransaction> toAdd, IEnumerable<BankTransaction> toRemove, CancellationToken cancellationToken = default);
}
