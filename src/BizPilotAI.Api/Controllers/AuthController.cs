using BizPilotAI.Application.Abstractions;
using BizPilotAI.Application.Modules.Identity;
using BizPilotAI.Contracts.Requests;
using BizPilotAI.Contracts.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BizPilotAI.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly AuthService _auth;
    private readonly ITenantContext _tenantContext;

    public AuthController(AuthService auth, ITenantContext tenantContext)
    {
        _auth = auth;
        _tenantContext = tenantContext;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Register([FromBody] RegisterRequest request, CancellationToken ct)
        => Ok(await _auth.RegisterAsync(request, ct));

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest request, CancellationToken ct)
        => Ok(await _auth.LoginAsync(request, ct));

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Refresh([FromBody] RefreshTokenRequest request, CancellationToken ct)
        => Ok(await _auth.RefreshAsync(request, ct));

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    public async Task<ActionResult<object>> ForgotPassword([FromBody] ForgotPasswordRequest request, CancellationToken ct)
        => Ok(new { message = await _auth.ForgotPasswordAsync(request, ct) });

    [HttpPost("switch-workspace/{workspaceId:guid}")]
    [Authorize]
    public async Task<ActionResult<AuthResponse>> SwitchWorkspace(Guid workspaceId, CancellationToken ct)
        => Ok(await _auth.SwitchWorkspaceAsync(_tenantContext.UserId, workspaceId, ct));
}
