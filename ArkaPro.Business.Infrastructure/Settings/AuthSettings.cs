namespace ArkaPro.Business.Infrastructure.Settings;

/// <summary>
/// ArkaPro.Auth.Api (seção Auth). Ele emite os tokens (RS256) e guarda e-mail, senha e sessões.
/// <list type="bullet">
/// <item>JwksUrl/Issuer/Audience: validação dos tokens (Auth__JwksUrl=http://arkapro-auth-api:8080/.well-known/jwks.json);</item>
/// <item>BaseUrl/ApiKey: chamadas daqui para lá (ApiKey = a do "arkapro-api" em Clients do Auth; só a exclusão de empresa).</item>
/// <item>O cadastro de conta não passa mais por aqui: o Auth chama o ArkaPro.App.Api.</item>
/// </list>
/// </summary>
public class AuthSettings
{
    public string JwksUrl { get; set; } = string.Empty;
    public string Issuer { get; set; } = "arkapro-auth";
    public string Audience { get; set; } = "arkapro-app";
    public string BaseUrl { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
}
