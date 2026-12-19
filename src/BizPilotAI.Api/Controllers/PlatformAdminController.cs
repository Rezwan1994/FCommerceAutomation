using BizPilotAI.Application.Modules.Billing;
using BizPilotAI.Contracts.Requests;
using BizPilotAI.Contracts.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BizPilotAI.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/admin")]
public sealed class PlatformAdminController : ControllerBase
{
    private readonly PlatformAdminService _admin;

    public PlatformAdminController(PlatformAdminService admin)
    {
        _admin = admin;
    }

    [HttpGet("plans")]
    public async Task<ActionResult<List<SubscriptionPlanDto>>> GetAllPlans(CancellationToken ct)
        => Ok(await _admin.GetAllPlansAsync(ct));

    [HttpPost("plans")]
    public async Task<ActionResult<SubscriptionPlanDto>> CreatePlan([FromBody] UpsertSubscriptionPlanRequest request, CancellationToken ct)
        => Ok(await _admin.CreatePlanAsync(request, ct));

    [HttpPut("plans/{id:guid}")]
    public async Task<ActionResult<SubscriptionPlanDto>> UpdatePlan(Guid id, [FromBody] UpsertSubscriptionPlanRequest request, CancellationToken ct)
        => Ok(await _admin.UpdatePlanAsync(id, request, ct));

    [HttpGet("tenants")]
    public async Task<ActionResult<List<AdminTenantSummaryDto>>> GetTenants(CancellationToken ct)
        => Ok(await _admin.GetTenantsAsync(ct));

    [HttpPut("tenants/{tenantId:guid}/subscription")]
    public async Task<ActionResult<AdminTenantSummaryDto>> UpdateTenantSubscription(
        Guid tenantId,
        [FromBody] UpdateTenantSubscriptionRequest request,
        CancellationToken ct)
        => Ok(await _admin.UpdateTenantSubscriptionAsync(tenantId, request, ct));
}
