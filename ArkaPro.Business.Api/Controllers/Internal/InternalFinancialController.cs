using Microsoft.AspNetCore.Mvc;
using ArkaPro.Business.Api.Security;
using ArkaPro.Business.Application.Interfaces;

namespace ArkaPro.Business.Api.Controllers.Internal;

/// <summary>
/// Leituras do ArkaPro.Financial.Api: unidades da empresa (confere o X-Operational-Unit-Id das telas).
/// Os dados do cliente final ele lê no ArkaPro.Customer.Api. Rede interna + Financial:InboundApiKey.
/// </summary>
[ApiController]
[Route("internal/financial/businesses/{businessId:guid}")]
[InternalApiKey(ConfigKey = "Financial:InboundApiKey")]
[ApiExplorerSettings(IgnoreApi = true)]
public class InternalFinancialController : ControllerBase
{
    private readonly IFinancialDirectory _directory;

    public InternalFinancialController(IFinancialDirectory directory) => _directory = directory;

    [HttpGet("units")]
    public async Task<IActionResult> Units(Guid businessId, CancellationToken ct) =>
        Ok(new { businessId, units = await _directory.GetOperationalUnitsAsync(businessId, ct) });
}
