using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ArkaPro.Business.Api.Security;

/// <summary>
/// Rotas internas chamadas pelo painel de gerenciamento (arkapro-manager-api) e pela API de IA
/// (arkapro-ia-api), nunca pelo navegador:
/// - X-Api-Key = a chave em <see cref="ConfigKey"/> (padrão Manager:ApiKey, a mesma do Internal__ApiKey
///   do painel; as rotas da IA usam Ia:ApiKey);
/// - só pelo nome da rede interna do Docker (host "arkapro-business-api"; em desenvolvimento, localhost).
///   Pelo domínio público (api.arkapro.com.br) responde 404, mesmo com a chave.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class InternalApiKeyAttribute : Attribute, IAuthorizationFilter
{
    public const string Header = "X-Api-Key";
    public const string InternalHost = "arkapro-business-api";

    /// <summary>Configuração com a chave aceita (ex.: "Ia:ApiKey"); várias separadas por vírgula.</summary>
    public string ConfigKey { get; set; } = "Manager:ApiKey";

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var http = context.HttpContext;
        var env = http.RequestServices.GetRequiredService<IWebHostEnvironment>();
        var host = http.Request.Host.Host;
        var hostAllowed = string.Equals(host, InternalHost, StringComparison.OrdinalIgnoreCase)
                          || (env.IsDevelopment() && host is "localhost" or "127.0.0.1");
        if (!hostAllowed)
        {
            context.Result = new NotFoundResult();
            return;
        }

        // Uma ou mais configurações separadas por vírgula (cada serviço que chama tem a sua chave)
        var configuration = http.RequestServices.GetRequiredService<IConfiguration>();
        var provided = http.Request.Headers[Header].ToString();
        var accepted = ConfigKey.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(key => configuration[key])
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Any(expected => !string.IsNullOrEmpty(provided)
                             && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected!), Encoding.UTF8.GetBytes(provided)));
        if (!accepted)
        {
            context.Result = new JsonResult(new { type = "unauthorized", title = "Chave de acesso inválida.", status = 401 })
            {
                StatusCode = StatusCodes.Status401Unauthorized,
            };
        }
    }
}
