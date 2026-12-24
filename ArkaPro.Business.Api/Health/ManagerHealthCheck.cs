using Microsoft.Extensions.Diagnostics.HealthChecks;
using ArkaPro.Business.Application.Interfaces;

namespace ArkaPro.Business.Api.Health;

/// <summary>
/// Conversa com o painel de gerenciamento (assinaturas). Sem configuração ou com a última chamada
/// falhando, a API fica "Degraded": as empresas sem cópia recente da assinatura ficam bloqueadas.
/// Confira aqui se Manager__BaseUrl e Manager__ApiKey estão certos na VPS.
/// </summary>
public class ManagerHealthCheck : IHealthCheck
{
    private readonly IManagerLinkStatus _link;
    private readonly IHostEnvironment _environment;

    public ManagerHealthCheck(IManagerLinkStatus link, IHostEnvironment environment)
    {
        _link        = link;
        _environment = environment;
    }

    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        if (!_link.Configured)
            return Task.FromResult(_environment.IsDevelopment()
                ? HealthCheckResult.Healthy("Painel não configurado (Development: uso liberado).")
                : HealthCheckResult.Degraded("Manager__BaseUrl vazio: todo uso fica bloqueado."));

        var data = new Dictionary<string, object>
        {
            ["ultimaRespostaOk"] = _link.LastSuccessAt?.ToString("O") ?? "nenhuma ainda",
            ["ultimaFalha"]      = _link.LastFailureAt?.ToString("O") ?? "nenhuma",
        };
        if (_link.LastError is not null) data["erro"] = _link.LastError;

        var failing = _link.LastFailureAt is not null && (_link.LastSuccessAt is null || _link.LastFailureAt > _link.LastSuccessAt);
        return Task.FromResult(failing
            ? HealthCheckResult.Degraded("Última chamada ao painel falhou (confira Manager__BaseUrl e Manager__ApiKey).", data: data)
            : HealthCheckResult.Healthy("Painel respondendo.", data));
    }
}
