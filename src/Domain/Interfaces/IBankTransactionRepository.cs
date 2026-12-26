namespace FinChat.Domain.Interfaces;

using FinChat.Domain.Entities;

public interface IBankTransactionRepository
{
    // intervalo semiaberto [startUtc, endUtc)
    Task<List<BankTransaction>> GetByPeriodAsync(DateTime startUtc, DateTime endUtc, CancellationToken cancellationToken = default);

    // data da transacao mais antiga guardada; null quando nao ha nenhuma
    Task<DateTime?> GetFirstDateAsync(CancellationToken cancellationToken = default);

    // saldo das contas (sem cartoes) no instante anterior a dateUtc
    Task<decimal> GetBalanceBeforeAsync(DateTime dateUtc, CancellationToken cancellationToken = default);

    // entidades rastreadas: alteracoes nelas sao gravadas por SaveSyncAsync
    Task<List<BankTransaction>> GetTrackedByAccountAsync(Guid bankAccountId, CancellationToken cancellationToken = default);
    Task SaveSyncAsync(IEnumerable<BankTransaction> toAdd, IEnumerable<BankTransaction> toRemove, CancellationToken cancellationToken = default);
}
