using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ArkaPro.Business.Application.Interfaces;

namespace ArkaPro.Business.Api.Controllers.Features;

public sealed record EnabledFeaturesResponse(IReadOnlyList<string> Features);

/// <summary>Recursos ligados para a empresa logada (definidos no painel de gerenciamento).</summary>
[ApiController]
[Route("api/features")]
[Produces("application/json")]
[Authorize]
public class FeaturesController : ControllerBase
{
    private readonly IFeatureGate _features;

    public FeaturesController(IFeatureGate features) => _features = features;

    /// <summary>Chaves ligadas (ex.: "ai.budget-analysis"). O app esconde o que não estiver aqui.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(EnabledFeaturesResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken) =>
        Ok(new EnabledFeaturesResponse(await _features.GetEnabledAsync(Guid.Parse(User.FindFirstValue("business_id")!), cancellationToken)));
}
