namespace FinChat.Application.Dtos.Pluggy;

public record PluggyItemDto(string Id, string ConnectorName, string Status);

public record PluggyAccountDto(string Id, string Type, string Name, decimal Balance);

// Date e sempre UTC; Amount vem como a Pluggy envia (pode ser negativo)
public record PluggyTransactionDto(
    string Id,
    string Description,
    decimal Amount,
    string Type,
    string Status,
    DateTime Date,
    string? PaymentMethod,
    string? PayerName,
    string? ReceiverName);
