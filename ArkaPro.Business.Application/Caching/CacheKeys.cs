using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ArkaPro.Business.Application.Interfaces;

namespace ArkaPro.Business.Application.Caching;

/// <summary>
/// Monta as chaves lógicas do cache (o prefixo de ambiente e o epoch são
/// adicionados pelo <see cref="ICacheService"/>). Toda chave de dado de empresa
/// carrega o businessId e as versões das áreas de que depende.
/// </summary>
public sealed class CacheKeys
{
    /// <summary>Incrementar quando o formato de algum DTO cacheado mudar.</summary>
    private const string Schema = "v1";

    private readonly ICacheService _cache;

    public CacheKeys(ICacheService cache) => _cache = cache;

    public static string UnitsOfMeasure() => $"{Schema}:uom:all";

    public static string MyProfile(Guid userId) => $"{Schema}:user:{userId}:profile";

    /// <summary>Dados de entrada do usuário (nome, e-mail, unidades e plano de cada empresa). Muda com o perfil.</summary>
    public static string Session(Guid userId) => $"{Schema}:session:{userId}";

    /// <summary>Se o usuário é responsável (Owner) pela empresa. O vínculo só nasce no cadastro.</summary>
    public static string Owner(Guid userId, Guid businessId) => $"{Schema}:owner:{userId}:{businessId}";

    /// <summary>Estado do onboarding da empresa para o usuário (boas-vindas só para o responsável).</summary>
    public static string Onboarding(Guid businessId, Guid userId) => $"{Schema}:biz:{businessId}:onboarding:{userId}";

    /// <summary>Empresa dona da unidade operacional (nunca muda). Para fluxos sem BusinessId, como o link público.</summary>
    public static string OperationalUnitBusiness(Guid operationalUnitId) => $"{Schema}:ou:{operationalUnitId}:business";

    /// <summary>Distância entre dois endereços (texto normalizado). Não depende de empresa.</summary>
    public static string Distance(string origin, string destination) =>
        $"{Schema}:distance:{Hash(origin.Trim().ToLowerInvariant() + "|" + destination.Trim().ToLowerInvariant())}";

    /// <summary>Chave de dado da empresa com as versões das áreas informadas.</summary>
    public async Task<string> ForBusinessAsync(Guid businessId, string name, object? parameters, CancellationToken ct, params CacheArea[] areas)
    {
        var sb = new StringBuilder($"{Schema}:biz:{businessId}:{name}");
        foreach (var area in areas)
            sb.Append(':').Append(area.ToString().ToLowerInvariant()[0]).Append(await _cache.GetVersionAsync(businessId, area, ct));
        if (parameters is not null) sb.Append(':').Append(Hash(JsonSerializer.Serialize(parameters)));
        return sb.ToString();
    }

    /// <summary>Hash curto e estável (filtros, endereços). 16 hex = 64 bits: colisão desprezível aqui.</summary>
    public static string Hash(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)))[..16];
}
