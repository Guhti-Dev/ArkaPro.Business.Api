using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using ArkaPro.Business.Application.Interfaces;
using ArkaPro.Business.Infrastructure.Settings;

namespace ArkaPro.Business.Infrastructure.Financial;

/// <summary>Estado atual do orçamento, no contrato de POST internal/budgets/sync do Financeiro.</summary>
public sealed record FinancialBudgetItem(string Description, decimal Quantity, decimal UnitPrice, decimal Total, Guid? ServiceId);

public sealed record FinancialBudgetPayload(
    Guid BusinessId,
    Guid OperationalUnitId,
    Guid BudgetPublicId,
    Guid BudgetVersionId,
    string Number,
    string Status,
    Guid ClientId,
    string ClientName,
    string? ClientDocument,
    string? ClientEmail,
    string? ClientPhone,
    decimal Total,
    decimal? Payment,
    string? PaymentType,
    DateTime? DecisionDate,
    string? Description,
    List<FinancialBudgetItem> Items);

public sealed record FinancialSyncResult(Guid? TitleId, string Outcome);

public sealed class FinancialClient : IFinancialClient
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _http;
    private readonly FinancialSettings _settings;

    public FinancialClient(HttpClient http, IOptions<FinancialSettings> settings)
    {
        _http     = http;
        _settings = settings.Value;
    }

    public bool Configured => !string.IsNullOrWhiteSpace(_settings.BaseUrl) && !string.IsNullOrWhiteSpace(_settings.ApiKey);

    public async Task<FinancialSyncResult> SyncBudgetAsync(FinancialBudgetPayload payload, CancellationToken cancellationToken)
    {
        using var request = Request(HttpMethod.Post, "internal/budgets/sync");
        request.Content = JsonContent.Create(payload, options: Json);
        var result = await SendAsync<FinancialSyncResult>(request, cancellationToken);
        return result ?? new FinancialSyncResult(null, "unknown");
    }

    public async Task<int> DeleteBusinessAsync(Guid businessId, CancellationToken cancellationToken = default)
    {
        using var request = Request(HttpMethod.Delete, $"internal/businesses/{businessId}");
        var result = await SendAsync<DeleteResult>(request, cancellationToken);
        return result?.Deleted ?? 0;
    }

    private HttpRequestMessage Request(HttpMethod method, string path)
    {
        if (!Configured) throw new FinancialServiceException("Financial__BaseUrl/Financial__ApiKey não configurados.");
        var request = new HttpRequestMessage(method, path);
        request.Headers.Add("X-Api-Key", _settings.ApiKey);
        return request;
    }

    private async Task<T?> SendAsync<T>(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await _http.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                throw new FinancialServiceException($"Financeiro respondeu {(int)response.StatusCode}: {Clip(body)}");
            }
            return await response.Content.ReadFromJsonAsync<T>(Json, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException && !cancellationToken.IsCancellationRequested)
        {
            throw new FinancialServiceException($"Financeiro indisponível: {ex.Message}", ex);
        }
    }

    private static string Clip(string text) => text.Length <= 300 ? text : text[..300];

    private sealed record DeleteResult(Guid BusinessId, int Deleted);
}
