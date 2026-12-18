using BizPilotAI.Domain.Common;
using BizPilotAI.Domain.Enums;

namespace BizPilotAI.Domain.Entities;

public class User : BaseEntity
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string NormalizedEmail { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public bool IsEmailVerified { get; set; }
    public bool IsPlatformSuperAdmin { get; set; }
    public string? EmailVerificationToken { get; set; }
    public string? PasswordResetToken { get; set; }
    public DateTimeOffset? PasswordResetExpiresAt { get; set; }

    public ICollection<TenantMember> Memberships { get; set; } = new List<TenantMember>();
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
}

public class RefreshToken : BaseEntity
{
    public Guid UserId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
    public string? ReplacedByTokenHash { get; set; }

    public bool IsActive => RevokedAt is null && ExpiresAt > DateTimeOffset.UtcNow;
    public User User { get; set; } = null!;
}

public class Tenant : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string BusinessType { get; set; } = "F-Commerce";
    public string DefaultLanguage { get; set; } = "bn";
    public string Currency { get; set; } = "BDT";
    public string TimeZone { get; set; } = "Asia/Dhaka";
    public bool IsActive { get; set; } = true;

    public ICollection<TenantMember> Members { get; set; } = new List<TenantMember>();
    public ICollection<ConnectedChannel> ConnectedChannels { get; set; } = new List<ConnectedChannel>();
}

public class TenantMember : TenantEntity
{
    public Guid UserId { get; set; }
    public Guid RoleId { get; set; }
    public TenantMemberStatus Status { get; set; } = TenantMemberStatus.Active;
    public DateTimeOffset JoinedAt { get; set; } = DateTimeOffset.UtcNow;

    public Tenant Tenant { get; set; } = null!;
    public User User { get; set; } = null!;
    public Role Role { get; set; } = null!;
}

public class Role : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public bool IsSystemRole { get; set; } = true;

    public ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
}

public class Permission : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
}

public class RolePermission
{
    public Guid RoleId { get; set; }
    public Guid PermissionId { get; set; }

    public Role Role { get; set; } = null!;
    public Permission Permission { get; set; } = null!;
}
