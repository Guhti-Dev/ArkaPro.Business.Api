namespace ArkaPro.Business.Infrastructure.Settings;

/// <summary>
/// ArkaPro.Financial.Api (seção Financial). Sem BaseUrl, os aprovados ficam na fila
/// (FINANCEIRO_SINCRONIZACAO) até configurar.
/// <list type="bullet">
/// <item>BaseUrl/ApiKey: envio daqui para lá (Financial__BaseUrl=http://arkapro-financial-api:8080;
/// ApiKey = a do "arkapro-api" em Clients do Financial);</item>
/// <item>InboundApiKey: chave que o Financial usa para ler unidades e clientes aqui (= App__ApiKey de lá).</item>
/// </list>
/// </summary>
public class FinancialSettings
{
    public string BaseUrl { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public string InboundApiKey { get; set; } = string.Empty;

    /// <summary>Intervalo entre as varreduras da fila.</summary>
    public int PollSeconds { get; set; } = 10;
}
