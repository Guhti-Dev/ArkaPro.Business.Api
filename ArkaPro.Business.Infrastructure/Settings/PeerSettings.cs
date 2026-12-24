namespace ArkaPro.Business.Infrastructure.Settings;

/// <summary>
/// Outro serviço do domínio (rede interna). BaseUrl ex.: http://arkapro-customer-api:8080;
/// ApiKey = a chave que aquele serviço aceita do Business (Business:InboundApiKey de lá).
/// </summary>
public class PeerSettings
{
    public string BaseUrl { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    /// <summary>Chave que aquele serviço usa para chamar as rotas internas daqui.</summary>
    public string InboundApiKey { get; set; } = string.Empty;
}
