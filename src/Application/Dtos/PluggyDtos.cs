namespace FinChat.Application.Dtos.Pluggy;

public record PluggyItemDto(string Id, string ConnectorName, string Status);

public record PluggyAccountDto(string Id, string Type, string Name, decimal Balance);
