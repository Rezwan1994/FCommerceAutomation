using BizPilotAI.Application.Abstractions;
using BizPilotAI.Application.Modules.Tenancy;
using BizPilotAI.Contracts.Requests;
using BizPilotAI.Contracts.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BizPilotAI.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/workspaces")]
public sealed class WorkspacesController : ControllerBase
{
    private readonly WorkspaceService _workspaces;
    private readonly ITenantContext _tenantContext;

    public WorkspacesController(WorkspaceService workspaces, ITenantContext tenantContext)
    {
        _workspaces = workspaces;
        _tenantContext = tenantContext;
    }

    [HttpGet]
    public async Task<ActionResult<List<WorkspaceSummaryDto>>> GetAll(CancellationToken ct)
        => Ok(await _workspaces.GetUserWorkspacesAsync(_tenantContext.UserId, ct));

    [HttpPost]
    public async Task<ActionResult<WorkspaceSummaryDto>> Create([FromBody] CreateWorkspaceRequest request, CancellationToken ct)
        => Ok(await _workspaces.CreateWorkspaceAsync(_tenantContext.UserId, request, ct));

    [HttpGet("active")]
    public async Task<ActionResult<WorkspaceSummaryDto>> GetActive(CancellationToken ct)
        => Ok(await _workspaces.GetActiveWorkspaceAsync(ct));

    [HttpPut("active")]
    public async Task<ActionResult<WorkspaceSummaryDto>> UpdateActive([FromBody] UpdateWorkspaceRequest request, CancellationToken ct)
        => Ok(await _workspaces.UpdateWorkspaceAsync(request, ct));

    [HttpGet("members")]
    public async Task<ActionResult<List<WorkspaceMemberDto>>> GetMembers(CancellationToken ct)
        => Ok(await _workspaces.GetMembersAsync(ct));

    [HttpPost("members")]
    public async Task<ActionResult<WorkspaceMemberDto>> InviteMember([FromBody] InviteMemberRequest request, CancellationToken ct)
        => Ok(await _workspaces.InviteMemberAsync(request, ct));

    [HttpPut("members/{memberId:guid}/role")]
    public async Task<ActionResult<WorkspaceMemberDto>> UpdateRole(Guid memberId, [FromBody] UpdateMemberRoleRequest request, CancellationToken ct)
        => Ok(await _workspaces.UpdateMemberRoleAsync(memberId, request, ct));
}
