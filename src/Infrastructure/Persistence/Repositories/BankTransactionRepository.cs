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

    public async Task<DateTime?> GetFirstDateAsync(CancellationToken cancellationToken = default)
    {
        return await _context.BankTransactions.MinAsync(t => (DateTime?)t.Date, cancellationToken);
    }

    // O app so recebe o saldo atual da Pluggy, entao o saldo passado e o atual desfazendo o que veio depois.
    // Pendentes ficam de fora porque ainda nao entraram no saldo.
    public async Task<decimal> GetBalanceBeforeAsync(DateTime dateUtc, CancellationToken cancellationToken = default)
    {
        var currentBalance = await _context.BankAccounts
            .Where(a => a.Type.ToUpper() != "CREDIT")
            .SumAsync(a => a.Balance, cancellationToken);

        var movedSince = await _context.BankTransactions
            .Where(t => t.Date >= dateUtc && !t.IsPending)
            .SumAsync(t => t.Type == BankTransactionType.Credit ? t.Amount : -t.Amount, cancellationToken);

        return currentBalance - movedSince;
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
