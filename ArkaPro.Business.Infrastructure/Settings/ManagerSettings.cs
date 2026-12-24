namespace ArkaPro.Business.Infrastructure.Settings;

/// <summary>
/// arkapro-manager-api (painel de gerenciamento). Na VPS: Manager__BaseUrl=http://arkapro-manager-api:8080
/// (rede interna) e Manager__ApiKey (= Internal__ApiKey de lá). Sem BaseUrl, todos os recursos ficam liberados.
/// </summary>
public class ManagerSettings
{
    public string BaseUrl { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>
    /// Sem BaseUrl, libera o uso em vez de bloquear (assinatura não verificável). Ligado só em
    /// Development pelo Program.cs — em produção, painel não configurado = uso bloqueado.
    /// </summary>
    public bool AllowWithoutManager { get; set; }
}
