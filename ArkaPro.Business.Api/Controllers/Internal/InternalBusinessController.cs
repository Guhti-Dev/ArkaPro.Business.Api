using Microsoft.AspNetCore.Mvc;
using ArkaPro.Business.Api.Security;
using ArkaPro.Business.Infrastructure.Lookups;

namespace ArkaPro.Business.Api.Controllers.Internal;

/// <summary>
/// Leituras dos outros serviços do domínio (Customer e Order): unidade → empresa, dados da
/// empresa para o orçamento, equipe da unidade e unidades do usuário. Rede interna + chave
/// de quem chama (Customer:InboundApiKey ou Order:InboundApiKey).
/// </summary>
[ApiController]
[Route("internal")]
[InternalApiKey(ConfigKey = "Customer:InboundApiKey,Order:InboundApiKey")]
[ApiExplorerSettings(IgnoreApi = true)]
public class InternalBusinessController : ControllerBase
{
    private readonly BusinessDirectory _directory;
    public InternalBusinessController(BusinessDirectory directory) => _directory = directory;

    /// <summary>Unidade e a empresa dona (404 se não existe).</summary>
    [HttpGet("units/{operationalUnitId:guid}")]
    public async Task<IActionResult> Unit(Guid operationalUnitId, CancellationToken ct)
    {
        var unit = await _directory.GetUnitAsync(operationalUnitId, ct);
        return unit is null ? NotFound() : Ok(unit);
    }

    /// <summary>Usuários dos colaboradores ativos da unidade (avisos do orçamento).</summary>
    [HttpGet("units/{operationalUnitId:guid}/user-ids")]
    public async Task<List<Guid>> UnitUsers(Guid operationalUnitId, CancellationToken ct) =>
        await _directory.GetStaffUserIdsAsync(operationalUnitId, ct);

    /// <summary>Dados cadastrais da empresa (nome, documento, contatos, endereço, logo).</summary>
    [HttpGet("businesses/{businessId:guid}/card")]
    public async Task<IActionResult> Card(Guid businessId, CancellationToken ct)
    {
        var card = await _directory.GetCardAsync(businessId, ct);
        return card is null ? NotFound() : Ok(card);
    }

    /// <summary>Unidades em que o usuário trabalha, de todas as empresas (sessão do app).</summary>
    [HttpGet("users/{userId:guid}/units")]
    public async Task<List<UserUnitDto>> UserUnits(Guid userId, CancellationToken ct) =>
        await _directory.GetUserUnitsAsync(userId, ct);
}
