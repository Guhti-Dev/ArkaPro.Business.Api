namespace ArkaPro.Business.Application.Services;

/// <summary>
/// Chave da logo da empresa no storage. O valor gravado em <c>BusinessProfile.LogoUrl</c>
/// é a KEY (não uma URL); a URL de leitura é montada sob demanda pelo <c>IStorageService</c>.
/// </summary>
public static class BusinessLogoKey
{
    /// <summary>Chave única por upload: cada logo nova tem uma URL nova, sem cache velho.</summary>
    public static string Create(Guid businessId, string extension) =>
        $"Empresa-{businessId}/Logo/{Guid.NewGuid():N}{extension}";

    /// <summary>
    /// Devolve a key a partir do valor gravado. Aceita a key atual e os formatos antigos:
    /// "logos/{id}/logo.ext" e URLs completas (<c>https://.../{key}</c>).
    /// Devolve string vazia quando não há logo.
    /// </summary>
    public static string Normalize(string? stored)
    {
        if (string.IsNullOrWhiteSpace(stored)) return string.Empty;
        if (!stored.StartsWith("http://") && !stored.StartsWith("https://")) return stored;

        foreach (var marker in new[] { "Empresa-", "logos/" })
        {
            var idx = stored.IndexOf(marker, StringComparison.Ordinal);
            if (idx >= 0) return stored[idx..];
        }
        return string.Empty;
    }
}
