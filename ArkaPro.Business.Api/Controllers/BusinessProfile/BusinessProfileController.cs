using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ArkaPro.Business.Application.UseCases.BusinessProfile.GetBusinessProfile.Contracts;
using ArkaPro.Business.Application.UseCases.BusinessProfile.GetBusinessProfile.Interfaces;
using ArkaPro.Business.Application.UseCases.BusinessProfile.RemoveBusinessLogo.Contracts;
using ArkaPro.Business.Application.UseCases.BusinessProfile.RemoveBusinessLogo.Interfaces;
using ArkaPro.Business.Application.UseCases.BusinessProfile.UploadBusinessLogo.Contracts;
using ArkaPro.Business.Application.UseCases.BusinessProfile.UploadBusinessLogo.Interfaces;
using ArkaPro.Business.Application.UseCases.BusinessProfile.UpsertBusinessProfile.Contracts;
using ArkaPro.Business.Application.UseCases.BusinessProfile.UpsertBusinessProfile.Interfaces;

namespace ArkaPro.Business.Api.Controllers.BusinessProfile;

[ApiController]
[Route("api/business-profile")]
[Produces("application/json")]
[Authorize]
public class BusinessProfileController : ControllerBase
{
    private readonly IGetBusinessProfileHandler    _getHandler;
    private readonly IUpsertBusinessProfileHandler _upsertHandler;
    private readonly IUploadBusinessLogoHandler    _uploadLogoHandler;
    private readonly IRemoveBusinessLogoHandler    _removeLogoHandler;

    public BusinessProfileController(
        IGetBusinessProfileHandler    getHandler,
        IUpsertBusinessProfileHandler upsertHandler,
        IUploadBusinessLogoHandler    uploadLogoHandler,
        IRemoveBusinessLogoHandler    removeLogoHandler)
    {
        _getHandler        = getHandler;
        _upsertHandler     = upsertHandler;
        _uploadLogoHandler = uploadLogoHandler;
        _removeLogoHandler = removeLogoHandler;
    }

    /// <summary>Retorna o perfil da empresa do usuário autenticado</summary>
    [HttpGet]
    [ProducesResponseType(typeof(GetBusinessProfileResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var businessId = Guid.Parse(User.FindFirstValue("business_id")!);
        var result = await _getHandler.HandleAsync(
            new GetBusinessProfileQuery(businessId), cancellationToken);
        return Ok(result);
    }

    /// <summary>Cria ou atualiza o perfil da empresa</summary>
    [HttpPut]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Upsert(
        [FromBody] UpsertBusinessProfileBody body,
        CancellationToken cancellationToken)
    {
        var businessId = Guid.Parse(User.FindFirstValue("business_id")!);
        await _upsertHandler.HandleAsync(new UpsertBusinessProfileCommand(
            businessId,
            body.Name, body.Document, body.DocumentType, body.TaxRegime,
            body.Phone, body.Email,
            body.PostalCode, body.Street, body.AddressNumber,
            body.Complement, body.Neighborhood, body.City, body.State), cancellationToken);
        return NoContent();
    }

    /// <summary>Faz upload da logo da empresa</summary>
    [HttpPost("logo")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(UploadBusinessLogoResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UploadLogo(
        IFormFile file,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
            return BadRequest("Nenhum arquivo enviado.");

        var allowed = new[] { "image/png", "image/jpeg", "image/jpg", "image/webp" };
        if (!allowed.Contains(file.ContentType.ToLower()))
            return BadRequest("Formato não suportado. Use PNG, JPG ou WebP.");

        if (file.Length > 2 * 1024 * 1024)
            return BadRequest("Arquivo muito grande. Máximo: 2MB.");

        var businessId = Guid.Parse(User.FindFirstValue("business_id")!);

        await using var stream = file.OpenReadStream();
        var result = await _uploadLogoHandler.HandleAsync(
            new UploadBusinessLogoCommand(businessId, stream, file.FileName, file.ContentType),
            cancellationToken);

        return Ok(result);
    }

    /// <summary>Remove a logo da empresa</summary>
    [HttpDelete("logo")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RemoveLogo(CancellationToken cancellationToken)
    {
        var businessId = Guid.Parse(User.FindFirstValue("business_id")!);
        await _removeLogoHandler.HandleAsync(new RemoveBusinessLogoCommand(businessId), cancellationToken);
        return NoContent();
    }
}

public record UpsertBusinessProfileBody(
    string Name,
    string? Document,
    string? DocumentType,
    string? TaxRegime,
    string? Phone,
    string? Email,
    string? PostalCode,
    string? Street,
    string? AddressNumber,
    string? Complement,
    string? Neighborhood,
    string? City,
    string? State
);
