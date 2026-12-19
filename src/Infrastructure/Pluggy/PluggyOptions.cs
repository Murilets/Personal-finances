namespace FinChat.Infrastructure.Pluggy;

public class PluggyOptions
{
    public const string SectionName = "Pluggy";

    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = "https://api.pluggy.ai/";
}
