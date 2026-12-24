using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ArkaPro.Business.Application.Interfaces;

namespace ArkaPro.Business.Api.Controllers.Files;

[ApiController]
[Route("api/files")]
[AllowAnonymous]
public partial class FilesController : ControllerBase
{
    /// <summary>
    /// Chaves geradas a cada upload terminam num GUID (ex.: ".../Logo/9f2c…e1.png" — ver
    /// BusinessLogoKey, ServiceImageKey, ProfilePhotoKey): o conteúdo de uma URL dessas nunca
    /// muda, então pode ficar em cache "para sempre" no navegador/CDN.
    /// </summary>
    [GeneratedRegex(@"/[0-9a-f]{32}\.[a-z0-9]{2,5}$", RegexOptions.IgnoreCase)]
    private static partial Regex ImmutableKey();

    private const string ImmutableCache = "public, max-age=31536000, immutable";   // 1 ano
    private const string LegacyCache    = "public, max-age=3600";                   // chaves antigas, reaproveitáveis

    private readonly IStorageService _storage;

    public FilesController(IStorageService storage) => _storage = storage;

    /// <summary>
    /// Faz proxy de qualquer arquivo do bucket. Endpoint público — autorização
    /// é controlada pela obscuridade da key (BusinessId GUID + caminho).
    /// Usado para evitar problemas de CORS/ATS/presigned-URL com Cloudflare R2.
    /// </summary>
    [HttpGet("{**path}")]
    public async Task<IActionResult> GetFile(string path, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(path)) return NotFound();

        var immutable = ImmutableKey().IsMatch(path);
        var etag = $"\"{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(path)))[..16]}\"";

        // Arquivo imutável que o navegador já tem: responde 304 sem ir ao R2
        if (immutable && Request.Headers.IfNoneMatch.Contains(etag))
        {
            Response.Headers.CacheControl = ImmutableCache;
            Response.Headers.ETag = etag;
            return StatusCode(StatusCodes.Status304NotModified);
        }

        var obj = await _storage.OpenReadAsync(path, cancellationToken);
        if (obj is null) return NotFound();

        Response.Headers.CacheControl = immutable ? ImmutableCache : LegacyCache;
        if (immutable) Response.Headers.ETag = etag;
        return File(obj.Content, obj.ContentType);
    }
}
