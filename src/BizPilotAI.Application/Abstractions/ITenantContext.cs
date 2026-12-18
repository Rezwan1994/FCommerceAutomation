namespace BizPilotAI.Application.Abstractions;

public interface ITenantContext
{
    Guid TenantId { get; }
    Guid UserId { get; }
    bool IsAuthenticated { get; }
    bool IsPlatformSuperAdmin { get; }
    bool BypassTenantFilter { get; }
    IReadOnlyCollection<string> Permissions { get; }
    bool HasPermission(string permission);
}

public interface IMutableTenantContext : ITenantContext
{
    void SetContext(Guid tenantId, Guid userId, bool isPlatformSuperAdmin, IEnumerable<string> permissions);
    void SetSystemTenantScope(Guid tenantId);
    void EnableBypass();
    void Clear();
}
