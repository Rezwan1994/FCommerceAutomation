using System.Text.RegularExpressions;
using BizPilotAI.Application.Abstractions;
using BizPilotAI.Contracts.Requests;
using BizPilotAI.Contracts.Responses;
using BizPilotAI.Domain.Constants;
using BizPilotAI.Domain.Entities;
using BizPilotAI.Domain.Enums;
using BizPilotAI.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace BizPilotAI.Application.Modules.Identity;

public sealed class AuthService
{
    private readonly IApplicationDbContext _db;
    private readonly IMutableTenantContext _tenantContext;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenService _jwt;

    public AuthService(
        IApplicationDbContext db,
        IMutableTenantContext tenantContext,
        IPasswordHasher passwordHasher,
        IJwtTokenService jwt)
    {
        _db = db;
        _tenantContext = tenantContext;
        _passwordHasher = passwordHasher;
        _jwt = jwt;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 6)
            throw new ValidationException("Valid email and password (min 6 characters) are required.");

        _tenantContext.EnableBypass();
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();

        if (await _db.Users.AnyAsync(u => u.NormalizedEmail == normalizedEmail, ct))
            throw new ConflictException("An account with this email already exists.");

        var ownerRole = await _db.Roles
            .Include(r => r.RolePermissions).ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(r => r.Name == SystemRoles.BusinessOwner, ct)
            ?? throw new DomainException("System roles are not initialized.");

        var starterPlan = await _db.SubscriptionPlans.FirstOrDefaultAsync(p => p.Name == "Starter", ct);

        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = request.Email.Trim(),
            NormalizedEmail = normalizedEmail,
            PasswordHash = _passwordHasher.Hash(request.Password),
            IsEmailVerified = true // Auto-verified in MVP; email verification token ready for SMTP integration
        };
        _db.Users.Add(user);

        var slug = await GenerateUniqueSlugAsync(request.WorkspaceName, ct);
        var tenant = new Tenant
        {
            Name = request.WorkspaceName.Trim(),
            Slug = slug,
            BusinessType = string.IsNullOrWhiteSpace(request.BusinessType) ? "F-Commerce" : request.BusinessType.Trim(),
            DefaultLanguage = "bn",
            Currency = "BDT",
            TimeZone = "Asia/Dhaka"
        };
        _db.Tenants.Add(tenant);
        await _db.SaveChangesAsync(ct);

        _tenantContext.SetSystemTenantScope(tenant.Id);

        _db.TenantMembers.Add(new TenantMember
        {
            TenantId = tenant.Id,
            UserId = user.Id,
            RoleId = ownerRole.Id,
            Status = TenantMemberStatus.Active
        });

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

        _db.BrandProfiles.Add(new BrandProfile
        {
            TenantId = tenant.Id,
            BusinessName = tenant.Name,
            Industry = tenant.BusinessType,
            Description = $"{tenant.Name} — Bangladeshi online business powered by BizPilot AI.",
            TargetAudience = "Facebook shoppers in Bangladesh",
            BrandVoice = "Friendly, polite, helpful Bangla & English"
        });

        var agent = new AiAgent
        {
            TenantId = tenant.Id,
            Name = $"{tenant.Name} Sales Assistant",
            SystemPrompt = $"You are the AI Sales Assistant for {tenant.Name}. Reply naturally in Bangla or English matching the customer's language. Always use product and inventory tools before stating prices or stock availability. Never invent stock or prices.",
            Language = "Both",
            Tone = "Friendly",
            IsEnabled = true,
            HumanHandoffEnabled = true,
            ConfidenceThreshold = 0.70m
        };
        _db.AiAgents.Add(agent);

        foreach (var tool in new[] { "search_products", "get_product_details", "check_inventory", "get_order_status", "create_lead", "create_order", "assign_human_agent", "add_customer_note" })
        {
            _db.AiAgentTools.Add(new AiAgentTool { TenantId = tenant.Id, AiAgentId = agent.Id, ToolCode = tool, IsEnabled = true });
        }

        await _db.SaveChangesAsync(ct);

        return await BuildAuthResponseAsync(user, tenant.Id, ct);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        _tenantContext.EnableBypass();
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, ct);

        if (user is null || !_passwordHasher.Verify(request.Password, user.PasswordHash))
            throw new ForbiddenException("Invalid email or password.");

        return await BuildAuthResponseAsync(user, request.WorkspaceId, ct);
    }

    public async Task<AuthResponse> RefreshAsync(RefreshTokenRequest request, CancellationToken ct = default)
    {
        _tenantContext.EnableBypass();
        var tokenHash = _jwt.HashToken(request.RefreshToken);
        var stored = await _db.RefreshTokens
            .Include(rt => rt.User)
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, ct);

        if (stored is null || !stored.IsActive)
            throw new ForbiddenException("Invalid or expired refresh token.");

        // Rotate refresh token
        stored.RevokedAt = DateTimeOffset.UtcNow;
        var auth = await BuildAuthResponseAsync(stored.User, request.WorkspaceId, ct);
        stored.ReplacedByTokenHash = _jwt.HashToken(auth.RefreshToken);
        await _db.SaveChangesAsync(ct);

        return auth;
    }

    public async Task<string> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken ct = default)
    {
        _tenantContext.EnableBypass();
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, ct);
        if (user is null) return "If an account exists, password reset instructions have been issued.";

        user.PasswordResetToken = Guid.NewGuid().ToString("N");
        user.PasswordResetExpiresAt = DateTimeOffset.UtcNow.AddHours(1);
        await _db.SaveChangesAsync(ct);

        return "If an account exists, password reset instructions have been issued.";
    }

    public async Task<AuthResponse> SwitchWorkspaceAsync(Guid userId, Guid targetWorkspaceId, CancellationToken ct = default)
    {
        _tenantContext.EnableBypass();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new NotFoundException(nameof(User), userId);

        return await BuildAuthResponseAsync(user, targetWorkspaceId, ct);
    }

    private async Task<AuthResponse> BuildAuthResponseAsync(User user, Guid? preferredWorkspaceId, CancellationToken ct)
    {
        _tenantContext.EnableBypass();
        var memberships = await _db.TenantMembers
            .Include(m => m.Tenant)
            .Include(m => m.Role).ThenInclude(r => r.RolePermissions).ThenInclude(rp => rp.Permission)
            .Where(m => m.UserId == user.Id && m.Status == TenantMemberStatus.Active && m.Tenant.IsActive)
            .OrderBy(m => m.JoinedAt)
            .ToListAsync(ct);

        if (memberships.Count == 0)
            throw new ForbiddenException("User has no active workspace memberships.");

        var active = preferredWorkspaceId.HasValue
            ? memberships.FirstOrDefault(m => m.TenantId == preferredWorkspaceId.Value)
              ?? throw new ForbiddenException("You do not have access to the requested workspace.")
            : memberships[0];

        var activePermissions = active.Role.RolePermissions.Select(rp => rp.Permission.Code).Distinct().ToList();
        var (accessToken, expiresAt) = _jwt.GenerateAccessToken(
            user.Id,
            user.Email,
            user.FullName,
            user.IsPlatformSuperAdmin,
            active.TenantId,
            active.Role.Name,
            activePermissions);

        var rawRefresh = _jwt.GenerateRefreshToken();
        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = _jwt.HashToken(rawRefresh),
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(14)
        });
        await _db.SaveChangesAsync(ct);

        var workspaceDtos = memberships.Select(m => new WorkspaceSummaryDto(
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

        var activeDto = workspaceDtos.First(w => w.Id == active.TenantId);

        return new AuthResponse(
            accessToken,
            rawRefresh,
            expiresAt,
            new UserProfileDto(user.Id, user.FullName, user.Email, user.IsEmailVerified, user.IsPlatformSuperAdmin),
            activeDto,
            workspaceDtos);
    }

    private async Task<string> GenerateUniqueSlugAsync(string workspaceName, CancellationToken ct)
    {
        var baseSlug = Regex.Replace(workspaceName.Trim().ToLowerInvariant(), @"[^a-z0-9]+", "-").Trim('-');
        if (string.IsNullOrWhiteSpace(baseSlug)) baseSlug = "workspace";

        var slug = baseSlug;
        var suffix = 1;
        while (await _db.Tenants.AnyAsync(t => t.Slug == slug, ct))
        {
            slug = $"{baseSlug}-{suffix++}";
        }
        return slug;
    }
}
