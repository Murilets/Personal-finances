namespace FinChat.Application.Dtos.BankConnections;

public record ConnectTokenResponse(string AccessToken);

public record CreateBankConnectionRequest(string PluggyItemId);

public record BankAccountResponse(Guid Id, string Type, string Name, decimal Balance);

public record BankConnectionResponse(
    Guid Id,
    string BankName,
    string Status,
    DateTime? LastSyncAt,
    List<BankAccountResponse> Accounts);
