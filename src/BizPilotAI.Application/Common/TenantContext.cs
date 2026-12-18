using BizPilotAI.Application.Abstractions;

namespace BizPilotAI.Application.Common;

public sealed class TenantContext : IMutableTenantContext
{
    private readonly HashSet<string> _permissions = new(StringComparer.OrdinalIgnoreCase);

    public Guid TenantId { get; private set; }
    public Guid UserId { get; private set; }
    public bool IsAuthenticated { get; private set; }
    public bool IsPlatformSuperAdmin { get; private set; }
    public bool BypassTenantFilter { get; private set; }
    public IReadOnlyCollection<string> Permissions => _permissions;

    public bool HasPermission(string permission) =>
        IsPlatformSuperAdmin || _permissions.Contains(permission);

    public void SetContext(Guid tenantId, Guid userId, bool isPlatformSuperAdmin, IEnumerable<string> permissions)
    {
        TenantId = tenantId;
        UserId = userId;
        IsAuthenticated = true;
        IsPlatformSuperAdmin = isPlatformSuperAdmin;
        BypassTenantFilter = false;
        _permissions.Clear();
        foreach (var permission in permissions)
        {
            _permissions.Add(permission);
        }
    }

    public void SetSystemTenantScope(Guid tenantId)
    {
        TenantId = tenantId;
        UserId = Guid.Empty;
        IsAuthenticated = false;
        IsPlatformSuperAdmin = false;
        BypassTenantFilter = false;
        _permissions.Clear();
    }

    public void EnableBypass()
    {
        BypassTenantFilter = true;
    }

    public void Clear()
    {
        TenantId = Guid.Empty;
        UserId = Guid.Empty;
        IsAuthenticated = false;
        IsPlatformSuperAdmin = false;
        BypassTenantFilter = false;
        _permissions.Clear();
    }
}
