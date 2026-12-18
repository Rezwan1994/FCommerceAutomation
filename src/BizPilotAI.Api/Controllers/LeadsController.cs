using BizPilotAI.Application.Modules.CRM;
using BizPilotAI.Contracts.Requests;
using BizPilotAI.Contracts.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BizPilotAI.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/leads")]
public sealed class LeadsController : ControllerBase
{
    private readonly LeadService _leads;

    public LeadsController(LeadService leads)
    {
        _leads = leads;
    }

    [HttpGet]
    public async Task<ActionResult<List<LeadDto>>> GetAll([FromQuery] string? status, CancellationToken ct)
        => Ok(await _leads.GetLeadsAsync(status, ct));

    [HttpPost]
    public async Task<ActionResult<LeadDto>> Create([FromBody] CreateLeadRequest request, CancellationToken ct)
        => Ok(await _leads.CreateLeadAsync(request, ct: ct));

    [HttpPut("{id:guid}/status")]
    public async Task<ActionResult<LeadDto>> UpdateStatus(Guid id, [FromBody] UpdateLeadStatusRequest request, CancellationToken ct)
        => Ok(await _leads.UpdateLeadStatusAsync(id, request, ct));
}
