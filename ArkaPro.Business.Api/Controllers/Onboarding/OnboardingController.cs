using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ArkaPro.Business.Application.Onboarding;

namespace ArkaPro.Business.Api.Controllers.Onboarding;

/// <summary>Onboarding da empresa. Hoje: o modal de boas-vindas do 1º acesso (só o responsável).</summary>
[ApiController]
[Route("api/onboarding")]
[Authorize]
[Produces("application/json")]
public class OnboardingController : ControllerBase
{
    private readonly OnboardingService _onboarding;

    public OnboardingController(OnboardingService onboarding) => _onboarding = onboarding;

    /// <summary><c>showWelcome</c> = abrir o modal de boas-vindas.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(OnboardingState), StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken ct) => Ok(await _onboarding.GetAsync(BusinessId(), UserId(), ct));

    /// <summary>Fechou o modal de boas-vindas: não abre mais.</summary>
    [HttpPost("welcome/dismiss")]
    [ProducesResponseType(typeof(OnboardingState), StatusCodes.Status200OK)]
    public async Task<IActionResult> DismissWelcome(CancellationToken ct) =>
        Ok(await _onboarding.DismissWelcomeAsync(BusinessId(), UserId(), ct));

    private Guid BusinessId() => Guid.Parse(User.FindFirstValue("business_id")!);
    private Guid UserId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")!);
}
