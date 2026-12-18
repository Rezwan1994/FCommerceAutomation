using System.Text.RegularExpressions;
using BizPilotAI.Application.Abstractions;
using BizPilotAI.Contracts.Requests;
using BizPilotAI.Contracts.Responses;
using BizPilotAI.Domain.Constants;
using BizPilotAI.Domain.Entities;
using BizPilotAI.Domain.Enums;
using BizPilotAI.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace BizPilotAI.Application.Modules.Tenancy;

public sealed class WorkspaceService
{
    private readonly IApplicationDbContext _db;
    private readonly IMutableTenantContext _tenantContext;
    private readonly IPasswordHasher _passwordHasher;

    public WorkspaceService(
        IApplicationDbContext db,
        IMutableTenantContext tenantContext,
        IPasswordHasher passwordHasher)
    {
        _db = db;
        _tenantContext = tenantContext;
        _passwordHasher = passwordHasher;
    }

    public async Task<List<WorkspaceSummaryDto>> GetUserWorkspacesAsync(Guid userId, CancellationToken ct = default)
    {
        var prevTenant = _tenantContext.TenantId;
        var prevBypass = _tenantContext.BypassTenantFilter;
        _tenantContext.EnableBypass();
        try
        {
            var memberships = await _db.TenantMembers
                .Include(m => m.Tenant)
                .Include(m => m.Role).ThenInclude(r => r.RolePermissions).ThenInclude(rp => rp.Permission)
                .Where(m => m.UserId == userId && m.Status == TenantMemberStatus.Active && m.Tenant.IsActive)
                .ToListAsync(ct);

            return memberships.Select(m => new WorkspaceSummaryDto(
                m.TenantId,
                m.Tenant.Name,
                m.Tenant.Slug,
                m.Tenant.BusinessType,
                m.Tenant.DefaultLanguage,
                m.Tenant.Currency,
                m.Tenant.TimeZone,
                m.Role.Name,
                m.Role.RolePermissions.Select(rp => rp.Permission.Code).Distinct().ToList()
            )).ToList();
        }
        finally
        {
            if (!prevBypass && prevTenant != Guid.Empty)
                _tenantContext.SetSystemTenantScope(prevTenant);
        }
    }

    public async Task<WorkspaceSummaryDto> CreateWorkspaceAsync(Guid userId, CreateWorkspaceRequest request, CancellationToken ct = default)
    {
        _tenantContext.EnableBypass();
        var ownerRole = await _db.Roles
            .Include(r => r.RolePermissions).ThenInclude(rp => rp.Permission)
            .FirstAsync(r => r.Name == SystemRoles.BusinessOwner, ct);

        var slugBase = Regex.Replace(request.Name.Trim().ToLowerInvariant(), @"[^a-z0-9]+", "-").Trim('-');
        if (string.IsNullOrWhiteSpace(slugBase)) slugBase = "workspace";
        var slug = slugBase;
        var i = 1;
        while (await _db.Tenants.AnyAsync(t => t.Slug == slug, ct)) slug = $"{slugBase}-{i++}";

        var tenant = new Tenant
        {
            Name = request.Name.Trim(),
            Slug = slug,
            BusinessType = request.BusinessType,
            DefaultLanguage = request.DefaultLanguage,
            Currency = request.Currency,
            TimeZone = request.TimeZone
        };
        _db.Tenants.Add(tenant);
        await _db.SaveChangesAsync(ct);

        _tenantContext.SetSystemTenantScope(tenant.Id);
        _db.TenantMembers.Add(new TenantMember
        {
            TenantId = tenant.Id,
            UserId = userId,
            RoleId = ownerRole.Id,
            Status = TenantMemberStatus.Active
        });

        var starterPlan = await _db.SubscriptionPlans.FirstOrDefaultAsync(p => p.Name == "Starter", ct);
        if (starterPlan is not null)
        {
            _db.TenantSubscriptions.Add(new TenantSubscription
            {
                TenantId = tenant.Id,
                SubscriptionPlanId = starterPlan.Id,
                Status = SubscriptionStatus.Trial,
                StartDate = DateTimeOffset.UtcNow,
                EndDate = DateTimeOffset.UtcNow.AddDays(14)
            });
        }

        await _db.SaveChangesAsync(ct);

        return new WorkspaceSummaryDto(
            tenant.Id, tenant.Name, tenant.Slug, tenant.BusinessType,
            tenant.DefaultLanguage, tenant.Currency, tenant.TimeZone,
            ownerRole.Name, ownerRole.RolePermissions.Select(rp => rp.Permission.Code).ToList());
    }

    public async Task<WorkspaceSummaryDto> GetActiveWorkspaceAsync(CancellationToken ct = default)
    {
        var tenant = await _db.Tenants.FirstOrDefaultAsync(t => t.Id == _tenantContext.TenantId, ct)
            ?? throw new NotFoundException(nameof(Tenant), _tenantContext.TenantId);

        var member = await _db.TenantMembers
            .Include(m => m.Role).ThenInclude(r => r.RolePermissions).ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(m => m.UserId == _tenantContext.UserId, ct)
            ?? throw new ForbiddenException();

        return new WorkspaceSummaryDto(
            tenant.Id, tenant.Name, tenant.Slug, tenant.BusinessType,
            tenant.DefaultLanguage, tenant.Currency, tenant.TimeZone,
            member.Role.Name, member.Role.RolePermissions.Select(rp => rp.Permission.Code).ToList());
    }

    public async Task<WorkspaceSummaryDto> UpdateWorkspaceAsync(UpdateWorkspaceRequest request, CancellationToken ct = default)
    {
        if (!_tenantContext.HasPermission(Permissions.WorkspaceManage))
            throw new ForbiddenException();

        var tenant = await _db.Tenants.FirstOrDefaultAsync(t => t.Id == _tenantContext.TenantId, ct)
            ?? throw new NotFoundException(nameof(Tenant), _tenantContext.TenantId);

        tenant.Name = request.Name.Trim();
        tenant.BusinessType = request.BusinessType.Trim();
        tenant.DefaultLanguage = request.DefaultLanguage.Trim();
        tenant.Currency = request.Currency.Trim();
        tenant.TimeZone = request.TimeZone.Trim();
        await _db.SaveChangesAsync(ct);

        return await GetActiveWorkspaceAsync(ct);
    }

    public async Task<List<WorkspaceMemberDto>> GetMembersAsync(CancellationToken ct = default)
    {
        var members = await _db.TenantMembers
            .Include(m => m.User)
            .Include(m => m.Role)
            .OrderBy(m => m.JoinedAt)
            .ToListAsync(ct);

        return members.Select(m => new WorkspaceMemberDto(
            m.Id, m.UserId, m.User.FullName, m.User.Email, m.Role.Name, m.Status.ToString(), m.JoinedAt
        )).ToList();
    }

    public async Task<WorkspaceMemberDto> InviteMemberAsync(InviteMemberRequest request, CancellationToken ct = default)
    {
        if (!_tenantContext.HasPermission(Permissions.TeamManage))
            throw new ForbiddenException();

        // Check subscription limit
        var sub = await _db.TenantSubscriptions.Include(s => s.SubscriptionPlan).FirstOrDefaultAsync(ct);
        var currentCount = await _db.TenantMembers.CountAsync(ct);
        if (sub is not null && currentCount >= sub.SubscriptionPlan.MaxTeamMembers)
            throw new ValidationException($"Your {sub.SubscriptionPlan.Name} plan allows up to {sub.SubscriptionPlan.MaxTeamMembers} team member(s). Upgrade to add more.");

        var role = await _db.Roles.FirstOrDefaultAsync(r => r.Name == request.RoleName && r.Name != SystemRoles.PlatformSuperAdmin, ct)
            ?? throw new ValidationException($"Invalid role '{request.RoleName}'.");

        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, ct);
        if (user is null)
        {
            user = new User
            {
                FullName = request.FullName.Trim(),
                Email = request.Email.Trim(),
                NormalizedEmail = normalizedEmail,
                PasswordHash = _passwordHasher.Hash("Welcome@123"), // Invited user temporary password
                IsEmailVerified = true
            };
            _db.Users.Add(user);
            await _db.SaveChangesAsync(ct);
        }

        if (await _db.TenantMembers.AnyAsync(m => m.UserId == user.Id, ct))
            throw new ConflictException("This user is already a member of the workspace.");

        var member = new TenantMember
        {
            TenantId = _tenantContext.TenantId,
            UserId = user.Id,
            RoleId = role.Id,
            Status = TenantMemberStatus.Active
        };
        _db.TenantMembers.Add(member);
        await _db.SaveChangesAsync(ct);

        return new WorkspaceMemberDto(member.Id, user.Id, user.FullName, user.Email, role.Name, member.Status.ToString(), member.JoinedAt);
    }

    public async Task<WorkspaceMemberDto> UpdateMemberRoleAsync(Guid memberId, UpdateMemberRoleRequest request, CancellationToken ct = default)
    {
        if (!_tenantContext.HasPermission(Permissions.TeamManage))
            throw new ForbiddenException();

        var member = await _db.TenantMembers.Include(m => m.User).Include(m => m.Role)
            .FirstOrDefaultAsync(m => m.Id == memberId, ct)
            ?? throw new NotFoundException(nameof(TenantMember), memberId);

        var role = await _db.Roles.FirstOrDefaultAsync(r => r.Name == request.RoleName && r.Name != SystemRoles.PlatformSuperAdmin, ct)
            ?? throw new ValidationException($"Invalid role '{request.RoleName}'.");

        member.RoleId = role.Id;
        await _db.SaveChangesAsync(ct);

        return new WorkspaceMemberDto(member.Id, member.UserId, member.User.FullName, member.User.Email, role.Name, member.Status.ToString(), member.JoinedAt);
    }
}
