namespace FinChat.Infrastructure.Persistence.Repositories;

using FinChat.Domain.Entities;
using FinChat.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

public class BankTransactionRepository : IBankTransactionRepository
{
    private readonly AppDbContext _context;

    public BankTransactionRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<BankTransaction>> GetByPeriodAsync(DateTime startUtc, DateTime endUtc, CancellationToken cancellationToken = default)
    {
        return await _context.BankTransactions
            .Include(t => t.BankAccount)
            .AsNoTracking()
            .Where(t => t.Date >= startUtc && t.Date < endUtc)
            .OrderByDescending(t => t.Date)
            .ThenByDescending(t => t.OccurredAt)
            .ThenBy(t => t.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<BankTransaction>> GetTrackedByAccountAsync(Guid bankAccountId, CancellationToken cancellationToken = default)
    {
        return await _context.BankTransactions
            .Where(t => t.BankAccountId == bankAccountId)
            .ToListAsync(cancellationToken);
    }

    public async Task SaveSyncAsync(IEnumerable<BankTransaction> toAdd, IEnumerable<BankTransaction> toRemove, CancellationToken cancellationToken = default)
    {
        _context.BankTransactions.RemoveRange(toRemove);
        _context.BankTransactions.AddRange(toAdd);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
