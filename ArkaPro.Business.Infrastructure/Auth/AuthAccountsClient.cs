using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ArkaPro.Business.Application.Interfaces;
using ArkaPro.Business.Infrastructure.Settings;

namespace ArkaPro.Business.Infrastructure.Auth;

public sealed class AuthAccountsClient : IAuthAccountsClient
{
    private readonly HttpClient _http;
    private readonly AuthSettings _settings;
    private readonly ILogger<AuthAccountsClient> _logger;

    public AuthAccountsClient(HttpClient http, IOptions<AuthSettings> settings, ILogger<AuthAccountsClient> logger)
    {
        _http     = http;
        _settings = settings.Value;
        _logger   = logger;
    }

    public async Task DeleteAccountAsync(Guid accountId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_settings.BaseUrl))
            throw new AuthServiceException("Auth__BaseUrl não configurada: a conta de acesso não foi excluída.");

        using var request = new HttpRequestMessage(HttpMethod.Delete, $"internal/accounts/{accountId}");
        request.Headers.Add("X-Api-Key", _settings.ApiKey);
        try
        {
            using var response = await _http.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode) return;
            _logger.LogError("Auth respondeu {Status} ao excluir a conta {Account}.", (int)response.StatusCode, accountId);
            throw new AuthServiceException($"Serviço de autenticação respondeu {(int)response.StatusCode} ao excluir a conta de acesso.");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            _logger.LogError(ex, "Auth indisponível ao excluir a conta {Account}.", accountId);
            throw new AuthServiceException("Serviço de autenticação indisponível: a conta de acesso não foi excluída.", ex);
        }
    }
}
