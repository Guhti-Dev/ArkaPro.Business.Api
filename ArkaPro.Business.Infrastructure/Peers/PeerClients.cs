using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using ArkaPro.Business.Application.Interfaces;
using ArkaPro.Business.Infrastructure.Settings;

namespace ArkaPro.Business.Infrastructure.Peers;

/// <summary>Base dos clientes HTTP dos outros serviços: X-Api-Key, JSON web e erros como <see cref="PeerServiceException"/>.</summary>
public abstract class PeerClient
{
    protected static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly HttpClient _http;
    private readonly PeerSettings _settings;
    protected abstract string Service { get; }

    protected PeerClient(HttpClient http, PeerSettings settings)
    {
        _http     = http;
        _settings = settings;
    }

    public bool Configured => !string.IsNullOrWhiteSpace(_settings.BaseUrl);

    protected async Task<T?> SendAsync<T>(HttpMethod method, string path, object? body, CancellationToken ct, bool notFoundAsNull = false)
    {
        if (!Configured) throw new PeerServiceException(Service, "serviço não configurado (BaseUrl vazia).");
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Add("X-Api-Key", _settings.ApiKey);
        if (body is not null) request.Content = JsonContent.Create(body, options: Json);
        HttpResponseMessage response;
        try
        {
            response = await _http.SendAsync(request, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            throw new PeerServiceException(Service, "fora do ar ou sem resposta.", ex);
        }
        using (response)
        {
            if (notFoundAsNull && response.StatusCode == HttpStatusCode.NotFound) return default;
            if (response.StatusCode == HttpStatusCode.UnprocessableEntity || response.StatusCode == HttpStatusCode.BadRequest)
            {
                var problem = await response.Content.ReadAsStringAsync(ct);
                throw new PeerValidationException(Service, (int)response.StatusCode, problem);
            }
            if (!response.IsSuccessStatusCode)
                throw new PeerServiceException(Service, $"respondeu {(int)response.StatusCode}.");
            if (response.StatusCode == HttpStatusCode.NoContent || typeof(T) == typeof(object)) return default;
            return await response.Content.ReadFromJsonAsync<T>(Json, ct);
        }
    }
}

/// <summary>O outro serviço recusou os dados (400/422): o corpo segue para quem chamou.</summary>
public sealed class PeerValidationException(string service, int status, string body) : Exception($"{service} recusou os dados: {body}")
{
    public string Service { get; } = service;
    public int Status { get; } = status;
    public string Body { get; } = body;
}

public sealed class CustomerServiceClient : PeerClient, ICustomerService
{
    protected override string Service => "Customer";
    public CustomerServiceClient(HttpClient http, IOptionsMonitor<PeerSettings> settings) : base(http, settings.Get("Customer")) { }

    public async Task<bool> DocumentExistsAsync(string number, CancellationToken cancellationToken = default)
    {
        var result = await SendAsync<DocumentExists>(HttpMethod.Get, $"internal/documents/exists?number={Uri.EscapeDataString(number)}", null, cancellationToken);
        return result?.Exists ?? false;
    }

    public async Task<PeerPurgeResult> PurgeAsync(PeerPurgeRequest request, CancellationToken cancellationToken = default) =>
        await SendAsync<PeerPurgeResult>(HttpMethod.Post, "internal/purge", request, cancellationToken) ?? new PeerPurgeResult([], []);

    private sealed record DocumentExists(bool Exists);
}

public sealed class OrderServiceClient : PeerClient, IOrderService
{
    protected override string Service => "Order";
    public OrderServiceClient(HttpClient http, IOptionsMonitor<PeerSettings> settings) : base(http, settings.Get("Order")) { }

    public async Task<PeerPurgeResult> PurgeAsync(PeerPurgeRequest request, CancellationToken cancellationToken = default) =>
        await SendAsync<PeerPurgeResult>(HttpMethod.Post, "internal/purge", request, cancellationToken) ?? new PeerPurgeResult([], []);
}
