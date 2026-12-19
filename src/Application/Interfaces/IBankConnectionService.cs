namespace FinChat.Application.Interfaces;

using FinChat.Application.Dtos.BankConnections;

public interface IBankConnectionService
{
    Task<ConnectTokenResponse> CreateConnectTokenAsync(CancellationToken ct = default);
    Task<BankConnectionResponse> ConnectAsync(CreateBankConnectionRequest request, CancellationToken ct = default);
    Task<BankConnectionResponse> GetCurrentAsync(CancellationToken ct = default);
    Task<BankConnectionResponse> SyncAsync(CancellationToken ct = default);
}
