using BizPilotAI.Application.Modules.Billing;
using BizPilotAI.Contracts.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BizPilotAI.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/v1/public")]
public sealed class PublicController : ControllerBase
{
    private readonly PlatformAdminService _platformAdmin;

    public PublicController(PlatformAdminService platformAdmin)
    {
        _platformAdmin = platformAdmin;
    }

    [HttpGet("plans")]
    public async Task<ActionResult<List<SubscriptionPlanDto>>> GetPlans(CancellationToken ct)
        => Ok(await _platformAdmin.GetPublicPlansAsync(ct));
}
