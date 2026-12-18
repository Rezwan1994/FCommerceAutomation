using BizPilotAI.Application.Modules.Analytics;
using BizPilotAI.Contracts.Requests;
using BizPilotAI.Contracts.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BizPilotAI.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/analytics")]
public sealed class AnalyticsController : ControllerBase
{
    private readonly AnalyticsService _analytics;

    public AnalyticsController(AnalyticsService analytics)
    {
        _analytics = analytics;
    }

    [HttpGet("overview")]
    public async Task<ActionResult<AnalyticsOverviewDto>> GetOverview(CancellationToken ct)
        => Ok(await _analytics.GetOverviewAsync(ct));

    [HttpGet("automation-rules")]
    public async Task<ActionResult<List<AutomationRuleDto>>> GetRules(CancellationToken ct)
        => Ok(await _analytics.GetAutomationRulesAsync(ct));

    [HttpPost("automation-rules")]
    public async Task<ActionResult<AutomationRuleDto>> CreateRule([FromBody] CreateAutomationRuleRequest request, CancellationToken ct)
        => Ok(await _analytics.CreateAutomationRuleAsync(request, ct));
}
