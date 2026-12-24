using Microsoft.AspNetCore.Mvc;
using ArkaPro.Business.Api.Security;
using ArkaPro.Business.Application.UseCases.Organizations.CreateOrganization.Contracts;
using ArkaPro.Business.Application.UseCases.Organizations.CreateOrganization.Interfaces;
using ArkaPro.Business.Infrastructure.Lookups;

namespace ArkaPro.Business.Api.Controllers.Internal;

/// <summary>
/// Chamadas do ArkaPro.App.Api (rede interna + chave App:InboundApiKey): criar organização e
/// listar as organizações de um usuário. Não aparecem no Swagger.
/// </summary>
[ApiController]
[Route("internal")]
[InternalApiKey(ConfigKey = "App:InboundApiKey")]
[ApiExplorerSettings(IgnoreApi = true)]
public class InternalOrganizationsController : ControllerBase
{
    private readonly ICreateOrganizationHandler _create;
    private readonly BusinessDirectory _directory;

    public InternalOrganizationsController(ICreateOrganizationHandler create, BusinessDirectory directory)
    {
        _create    = create;
        _directory = directory;
    }

    /// <summary>Cria a organização com o id pedido (201) ou devolve a que já existe com ele (200).</summary>
    [HttpPost("organizations")]
    public async Task<IActionResult> Create([FromBody] CreateOrganizationCommand command, CancellationToken ct)
    {
        var result = await _create.HandleAsync(command, ct);
        return result.Created ? StatusCode(StatusCodes.Status201Created, result) : Ok(result);
    }

    /// <summary>Organizações de que o usuário faz parte (vínculos ativos), a principal primeiro.</summary>
    [HttpGet("users/{userId:guid}/organizations")]
    public async Task<List<UserOrganizationDto>> UserOrganizations(Guid userId, CancellationToken ct) =>
        await _directory.GetUserOrganizationsAsync(userId, ct);
}
