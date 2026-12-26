namespace FinChat.Infrastructure.Pluggy;

using System.Net.Http.Json;
using System.Text.Json;
using FinChat.Application.Dtos.Pluggy;
using FinChat.Application.Interfaces;
using FinChat.Domain.Exceptions;
using Microsoft.Extensions.Options;

public class PluggyClient : IPluggyClient
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private readonly HttpClient _httpClient;
    private readonly PluggyOptions _options;
    private readonly SemaphoreSlim _authLock = new(1, 1);
    private string? _apiKey;
    private DateTime _apiKeyExpiresAt = DateTime.MinValue;

    public PluggyClient(HttpClient httpClient, IOptions<PluggyOptions> options)
    {
        _options = options.Value;
        _httpClient = httpClient;
        _httpClient.BaseAddress = new Uri(_options.BaseUrl);
    }

    public async Task<string> CreateConnectTokenAsync(CancellationToken ct = default)
    {
        using var response = await SendAsync(HttpMethod.Post, "connect_token", ct);
        var payload = await response.Content.ReadFromJsonAsync<ConnectTokenWire>(JsonOptions, ct)
            ?? throw new DomainException("A Pluggy nao retornou um connect token valido", 502);

        return payload.AccessToken;
    }

    public async Task<PluggyItemDto> GetItemAsync(string itemId, CancellationToken ct = default)
    {
        using var response = await SendAsync(HttpMethod.Get, $"items/{itemId}", ct);
        var payload = await response.Content.ReadFromJsonAsync<ItemWire>(JsonOptions, ct)
            ?? throw new DomainException("A Pluggy nao retornou dados do item", 502);

        return new PluggyItemDto(payload.Id, payload.Connector?.Name ?? "Banco", payload.Status);
    }

    public async Task<List<PluggyAccountDto>> GetAccountsAsync(string itemId, CancellationToken ct = default)
    {
        using var response = await SendAsync(HttpMethod.Get, $"accounts?itemId={itemId}", ct);
        var payload = await response.Content.ReadFromJsonAsync<PageWire<AccountWire>>(JsonOptions, ct)
            ?? throw new DomainException("A Pluggy nao retornou as contas do item", 502);

        return payload.Results
            .Select(a => new PluggyAccountDto(a.Id, a.Type, a.MarketingName ?? a.Name, a.Balance))
            .ToList();
    }

    public async Task<List<PluggyTransactionDto>> GetTransactionsAsync(string accountId, DateOnly dateFrom, CancellationToken ct = default)
    {
        var transactions = new List<PluggyTransactionDto>();
        string? query = $"?accountId={accountId}&dateFrom={dateFrom:yyyy-MM-dd}";

        // paginacao por cursor: "next" ja e a query string pronta da proxima pagina
        while (!string.IsNullOrEmpty(query))
        {
            using var response = await SendAsync(HttpMethod.Get, $"v2/transactions{query}", ct);
            var payload = await response.Content.ReadFromJsonAsync<CursorPageWire<TransactionWire>>(JsonOptions, ct)
                ?? throw new DomainException("A Pluggy nao retornou as transacoes da conta", 502);

            transactions.AddRange(payload.Results.Select(t => new PluggyTransactionDto(
                t.Id,
                t.Description ?? string.Empty,
                t.AmountInAccountCurrency ?? t.Amount,
                t.Type,
                t.Status ?? "POSTED",
                ToUtc(t.Date),
                t.PaymentData?.PaymentMethod,
                t.PaymentData?.Payer?.Name,
                t.PaymentData?.Receiver?.Name)));

            query = payload.Next;
        }

        return transactions;
    }

    public async Task<List<PluggyInvestmentDto>> GetInvestmentsAsync(string itemId, CancellationToken ct = default)
    {
        var investments = new List<PluggyInvestmentDto>();
        var totalPages = 1;

        for (var page = 1; page <= totalPages; page++)
        {
            using var response = await SendAsync(HttpMethod.Get, $"investments?itemId={itemId}&page={page}", ct);
            var payload = await response.Content.ReadFromJsonAsync<PageWire<InvestmentWire>>(JsonOptions, ct)
                ?? throw new DomainException("A Pluggy nao retornou os investimentos", 502);

            investments.AddRange(payload.Results.Select(i => new PluggyInvestmentDto(i.Id, i.Type, i.Subtype, i.Status, i.Balance)));
            totalPages = payload.TotalPages;
        }

        return investments;
    }

    // data sem fuso (ex: "2025-06-05") e tratada como UTC
    private static DateTime ToUtc(DateTime value) => value.Kind == DateTimeKind.Unspecified
        ? DateTime.SpecifyKind(value, DateTimeKind.Utc)
        : value.ToUniversalTime();

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, CancellationToken ct)
    {
        var apiKey = await EnsureApiKeyAsync(ct);

        using var request = new HttpRequestMessage(method, path);
        request.Headers.Add("X-API-KEY", apiKey);

        var response = await _httpClient.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            var detail = await response.Content.ReadAsStringAsync(ct);
            throw new DomainException($"Erro ao chamar a Pluggy ({(int)response.StatusCode}): {detail}", 502);
        }

        return response;
    }

    private async Task<string> EnsureApiKeyAsync(CancellationToken ct)
    {
        if (_apiKey is not null && DateTime.UtcNow < _apiKeyExpiresAt)
            return _apiKey;

        await _authLock.WaitAsync(ct);
        try
        {
            if (_apiKey is not null && DateTime.UtcNow < _apiKeyExpiresAt)
                return _apiKey;

            using var request = new HttpRequestMessage(HttpMethod.Post, "auth")
            {
                Content = JsonContent.Create(new AuthRequestWire(_options.ClientId, _options.ClientSecret))
            };

            using var response = await _httpClient.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                var detail = await response.Content.ReadAsStringAsync(ct);
                throw new DomainException($"Falha ao autenticar na Pluggy ({(int)response.StatusCode}): {detail}", 502);
            }

            var payload = await response.Content.ReadFromJsonAsync<AuthResponseWire>(JsonOptions, ct)
                ?? throw new DomainException("A Pluggy nao retornou uma API key valida", 502);

            _apiKey = payload.ApiKey;
            // a API key da Pluggy expira em 2h; renova um pouco antes por seguranca
            _apiKeyExpiresAt = DateTime.UtcNow.AddHours(1).AddMinutes(45);

            return _apiKey;
        }
        finally
        {
            _authLock.Release();
        }
    }

    private record AuthRequestWire(string ClientId, string ClientSecret);
    private record AuthResponseWire(string ApiKey);
    private record ConnectTokenWire(string AccessToken);
    private record PageWire<T>(int Page, int Total, int TotalPages, List<T> Results);
    private record ItemWire(string Id, ConnectorWire? Connector, string Status);
    private record ConnectorWire(string Name);
    private record AccountWire(string Id, string Type, string Name, string? MarketingName, decimal Balance);
    private record CursorPageWire<T>(List<T> Results, string? Next);
    private record TransactionWire(
        string Id,
        string? Description,
        decimal Amount,
        decimal? AmountInAccountCurrency,
        string Type,
        string? Status,
        DateTime Date,
        PaymentDataWire? PaymentData);
    private record PaymentDataWire(string? PaymentMethod, PaymentPartyWire? Payer, PaymentPartyWire? Receiver);
    private record PaymentPartyWire(string? Name);
    private record InvestmentWire(string Id, string Type, string? Subtype, string? Status, decimal Balance);
}
