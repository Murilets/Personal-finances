namespace FinChat.Application.Dtos.BankConnections;

public record ConnectTokenResponse(string AccessToken);

public record CreateBankConnectionRequest(string PluggyItemId);

public record BankAccountResponse(Guid Id, string Type, string Name, decimal Balance);

// TotalInvested: valor liquido, ja sem IR e IOF
public record BankConnectionResponse(
    Guid Id,
    string BankName,
    string Status,
    DateTime? LastSyncAt,
    List<BankAccountResponse> Accounts,
    decimal TotalInvested);
