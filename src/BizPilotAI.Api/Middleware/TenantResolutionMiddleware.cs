using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using BizPilotAI.Application.Abstractions;

namespace BizPilotAI.Api.Middleware;

/// <summary>
/// Resolves TenantId, UserId, and RBAC permissions strictly from verified JWT claims.
/// Never trusts TenantId values supplied in request bodies or query parameters.
/// </summary>
public sealed class TenantResolutionMiddleware
{
    private readonly RequestDelegate _next;

    public TenantResolutionMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, IMutableTenantContext tenantContext)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var userIdStr = context.User.FindFirstValue(ClaimTypes.NameIdentifier)
                            ?? context.User.FindFirstValue(JwtRegisteredClaimNames.Sub);
            var tenantIdStr = context.User.FindFirstValue("tenant_id");
            var isSuperAdmin = string.Equals(context.User.FindFirstValue("super_admin"), "true", StringComparison.OrdinalIgnoreCase);
            var permissions = context.User.FindAll("perm").Select(c => c.Value).ToList();

            if (Guid.TryParse(userIdStr, out var userId) && Guid.TryParse(tenantIdStr, out var tenantId))
            {
                tenantContext.SetContext(tenantId, userId, isSuperAdmin, permissions);
            }
        }

        await _next(context);
    }
}
