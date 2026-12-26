namespace FinChat.Application.Interfaces;

using FinChat.Application.Dtos.Pluggy;

public interface IPluggyClient
{
    Task<string> CreateConnectTokenAsync(CancellationToken ct = default);
    Task<PluggyItemDto> GetItemAsync(string itemId, CancellationToken ct = default);
    Task<List<PluggyAccountDto>> GetAccountsAsync(string itemId, CancellationToken ct = default);
    Task<List<PluggyTransactionDto>> GetTransactionsAsync(string accountId, DateOnly dateFrom, CancellationToken ct = default);
    Task<List<PluggyInvestmentDto>> GetInvestmentsAsync(string itemId, CancellationToken ct = default);
}
