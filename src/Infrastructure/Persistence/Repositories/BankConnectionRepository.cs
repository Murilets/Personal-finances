namespace FinChat.Infrastructure.Persistence.Repositories;

using FinChat.Domain.Entities;
using FinChat.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

public class BankConnectionRepository : IBankConnectionRepository
{
    private readonly AppDbContext _context;

    public BankConnectionRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<BankConnection?> GetCurrentAsync(CancellationToken cancellationToken = default)
    {
        return await _context.BankConnections
            .Include(b => b.Accounts)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<BankConnection?> GetByPluggyItemIdAsync(string pluggyItemId, CancellationToken cancellationToken = default)
    {
        return await _context.BankConnections
            .Include(b => b.Accounts)
            .FirstOrDefaultAsync(b => b.PluggyItemId == pluggyItemId, cancellationToken);
    }

    public async Task AddAsync(BankConnection connection, CancellationToken cancellationToken = default)
    {
        await _context.BankConnections.AddAsync(connection, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(BankConnection connection, CancellationToken cancellationToken = default)
    {
        // connection vem de uma busca rastreada (GetCurrentAsync/GetByPluggyItemIdAsync); chamar
        // Update() aqui misturaria contas novas (ainda nao rastreadas, mas com Id ja preenchido)
        // com as existentes, e o EF marcaria as novas como Modified em vez de Added.
        await _context.SaveChangesAsync(cancellationToken);
    }
}
