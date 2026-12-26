namespace FinChat.Application.Tests;

using FinChat.Application.Dtos.Pluggy;
using FinChat.Application.Interfaces;
using FinChat.Application.Services;
using FinChat.Domain.Entities;
using FinChat.Domain.Interfaces;

public class BankConnectionServiceTests
{
    private readonly FakeConnections _connections = new();
    private readonly FakePluggy _pluggy = new();

    [Fact]
    public async Task Total_investido_soma_o_saldo_liquido_dos_CDBs_ativos()
    {
        _pluggy.Investments =
        [
            Cdb("a", 1000.50m),
            Cdb("b", 200),
            Cdb("b", 200),
            Cdb("c", 999) with { Status = "TOTAL_WITHDRAWAL" },
            Cdb("d", 999) with { Subtype = "TREASURY" },
            Cdb("e", 999) with { Type = "EQUITY", Subtype = "STOCK" }
        ];

        Assert.Equal(1200.50m, await SyncAsync());
    }

    [Fact]
    public async Task Lista_vazia_da_Pluggy_mantem_o_ultimo_total()
    {
        _pluggy.Investments = [Cdb("a", 1000)];
        await SyncAsync();

        _pluggy.Investments = [];

        Assert.Equal(1000, await SyncAsync());
    }

    [Fact]
    public async Task Tudo_resgatado_zera_o_total()
    {
        _pluggy.Investments = [Cdb("a", 1000)];
        await SyncAsync();

        _pluggy.Investments = [Cdb("a", 0) with { Status = "TOTAL_WITHDRAWAL" }];

        Assert.Equal(0, await SyncAsync());
    }

    private async Task<decimal> SyncAsync()
    {
        var service = new BankConnectionService(_connections, new FakeTransactions(), _pluggy, TimeProvider.System);
        return (await service.SyncAsync()).TotalInvested;
    }

    private static PluggyInvestmentDto Cdb(string id, decimal net) => new(id, "FIXED_INCOME", "CDB", "ACTIVE", net);

    private sealed class FakeConnections : IBankConnectionRepository
    {
        private readonly BankConnection _connection = BankConnection.Create("item", "Banco", "UPDATED");

        public Task<BankConnection?> GetCurrentAsync(CancellationToken ct = default) => Task.FromResult<BankConnection?>(_connection);
        public Task<BankConnection?> GetByPluggyItemIdAsync(string id, CancellationToken ct = default) => throw new NotSupportedException();
        public Task AddAsync(BankConnection connection, CancellationToken ct = default) => throw new NotSupportedException();
        public Task UpdateAsync(BankConnection connection, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class FakeTransactions : IBankTransactionRepository
    {
        public Task<List<BankTransaction>> GetByPeriodAsync(DateTime start, DateTime end, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<DateTime?> GetFirstDateAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<decimal> GetBalanceBeforeAsync(DateTime date, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<List<BankTransaction>> GetTrackedByAccountAsync(Guid id, CancellationToken ct = default) => throw new NotSupportedException();
        public Task SaveSyncAsync(IEnumerable<BankTransaction> toAdd, IEnumerable<BankTransaction> toRemove, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class FakePluggy : IPluggyClient
    {
        public List<PluggyInvestmentDto> Investments { get; set; } = [];

        public Task<List<PluggyInvestmentDto>> GetInvestmentsAsync(string itemId, CancellationToken ct = default) => Task.FromResult(Investments);
        public Task<PluggyItemDto> GetItemAsync(string itemId, CancellationToken ct = default) => Task.FromResult(new PluggyItemDto(itemId, "Banco", "UPDATED"));
        public Task<List<PluggyAccountDto>> GetAccountsAsync(string itemId, CancellationToken ct = default) => Task.FromResult(new List<PluggyAccountDto>());
        public Task<string> CreateConnectTokenAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<List<PluggyTransactionDto>> GetTransactionsAsync(string accountId, DateOnly dateFrom, CancellationToken ct = default) => throw new NotSupportedException();
    }
}
