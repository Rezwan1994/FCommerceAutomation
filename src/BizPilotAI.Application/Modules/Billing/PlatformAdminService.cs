using System.Text.Json;
using BizPilotAI.Application.Abstractions;
using BizPilotAI.Contracts.Requests;
using BizPilotAI.Contracts.Responses;
using BizPilotAI.Domain.Entities;
using BizPilotAI.Domain.Enums;
using BizPilotAI.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace BizPilotAI.Application.Modules.Billing;

public sealed class SubscriptionGuard
{
    private readonly IApplicationDbContext _db;

    public SubscriptionGuard(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<TenantSubscription?> EnsureActiveSubscriptionAsync(
        bool requireMarketingStudio = false,
        bool requireContentScheduling = false,
        CancellationToken ct = default)
    {
        var sub = await _db.TenantSubscriptions
            .Include(s => s.SubscriptionPlan)
            .FirstOrDefaultAsync(ct);

        if (sub is null) return null;

        if (sub.Status is SubscriptionStatus.Suspended or SubscriptionStatus.Cancelled)
            throw new ForbiddenException($"Your workspace subscription is {sub.Status}. Please contact support or renew to continue.");

        if (sub.EndDate.HasValue && sub.EndDate.Value < DateTimeOffset.UtcNow)
            throw new ForbiddenException("Your subscription or trial has expired. Please renew your plan to continue.");

        if (requireMarketingStudio && !sub.SubscriptionPlan.AllowMarketingStudio)
            throw new ForbiddenException($"AI Marketing Studio is not included in the {sub.SubscriptionPlan.Name} plan. Please upgrade.");

        if (requireContentScheduling && !sub.SubscriptionPlan.AllowContentScheduling)
            throw new ForbiddenException($"Content Scheduling & Publishing is not included in the {sub.SubscriptionPlan.Name} plan. Upgrade to Growth or higher.");

        return sub;
    }
}

public sealed class PlatformAdminService
{
    private readonly IApplicationDbContext _db;
    private readonly IMutableTenantContext _tenantContext;

    public PlatformAdminService(IApplicationDbContext db, IMutableTenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<List<SubscriptionPlanDto>> GetPublicPlansAsync(CancellationToken ct = default)
    {
        var plans = await _db.SubscriptionPlans
            .Where(p => p.IsActive)
            .OrderBy(p => p.DisplayOrder)
            .ThenBy(p => p.MonthlyPriceBdt)
            .ToListAsync(ct);

        return plans.Select(ToDto).ToList();
    }

    public async Task<List<SubscriptionPlanDto>> GetAllPlansAsync(CancellationToken ct = default)
    {
        EnsureSuperAdmin();
        var plans = await _db.SubscriptionPlans
            .OrderBy(p => p.DisplayOrder)
            .ThenBy(p => p.MonthlyPriceBdt)
            .ToListAsync(ct);

        return plans.Select(ToDto).ToList();
    }

    public async Task<SubscriptionPlanDto> CreatePlanAsync(UpsertSubscriptionPlanRequest request, CancellationToken ct = default)
    {
        EnsureSuperAdmin();
        if (await _db.SubscriptionPlans.AnyAsync(p => p.Name == request.Name.Trim(), ct))
            throw new ConflictException($"Plan '{request.Name}' already exists.");

        var plan = new SubscriptionPlan
        {
            Name = request.Name.Trim(),
            Tagline = request.Tagline.Trim(),
            MonthlyPriceBdt = request.MonthlyPriceBdt,
            MaxChannels = request.MaxChannels,
            MaxTeamMembers = request.MaxTeamMembers,
            MaxAiCredits = request.MaxAiCredits,
            MaxProducts = request.MaxProducts,
            AllowMarketingStudio = request.AllowMarketingStudio,
            AllowContentScheduling = request.AllowContentScheduling,
            FeaturesJson = JsonSerializer.Serialize(request.Features ?? []),
            IsPopular = request.IsPopular,
            DisplayOrder = request.DisplayOrder,
            IsActive = request.IsActive
        };
        _db.SubscriptionPlans.Add(plan);
        await _db.SaveChangesAsync(ct);
        return ToDto(plan);
    }

    public async Task<SubscriptionPlanDto> UpdatePlanAsync(Guid planId, UpsertSubscriptionPlanRequest request, CancellationToken ct = default)
    {
        EnsureSuperAdmin();
        var plan = await _db.SubscriptionPlans.FirstOrDefaultAsync(p => p.Id == planId, ct)
            ?? throw new NotFoundException(nameof(SubscriptionPlan), planId);

        plan.Name = request.Name.Trim();
        plan.Tagline = request.Tagline.Trim();
        plan.MonthlyPriceBdt = request.MonthlyPriceBdt;
        plan.MaxChannels = request.MaxChannels;
        plan.MaxTeamMembers = request.MaxTeamMembers;
        plan.MaxAiCredits = request.MaxAiCredits;
        plan.MaxProducts = request.MaxProducts;
        plan.AllowMarketingStudio = request.AllowMarketingStudio;
        plan.AllowContentScheduling = request.AllowContentScheduling;
        plan.FeaturesJson = JsonSerializer.Serialize(request.Features ?? []);
        plan.IsPopular = request.IsPopular;
        plan.DisplayOrder = request.DisplayOrder;
        plan.IsActive = request.IsActive;

        await _db.SaveChangesAsync(ct);
        return ToDto(plan);
    }

    public async Task<List<AdminTenantSummaryDto>> GetTenantsAsync(CancellationToken ct = default)
    {
        EnsureSuperAdmin();
        var prevTenant = _tenantContext.TenantId;
        var prevBypass = _tenantContext.BypassTenantFilter;
        _tenantContext.EnableBypass();

        try
        {
            var tenants = await _db.Tenants.OrderByDescending(t => t.CreatedAt).ToListAsync(ct);
            var subs = await _db.TenantSubscriptions.Include(s => s.SubscriptionPlan).ToListAsync(ct);
            var members = await _db.TenantMembers.Include(m => m.User).Include(m => m.Role).ToListAsync(ct);
            var channelCounts = await _db.ConnectedChannels
                .Where(c => c.ConnectionStatus == ConnectionStatus.Connected)
                .GroupBy(c => c.TenantId)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count, ct);
            var productCounts = await _db.Products
                .GroupBy(p => p.TenantId)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count, ct);

            var monthStart = new DateTimeOffset(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, TimeSpan.Zero);
            var aiCounts = await _db.AiUsageLogs
                .Where(u => u.CreatedAt >= monthStart)
                .GroupBy(u => u.TenantId)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count, ct);

            return tenants.Select(t =>
            {
                var sub = subs.FirstOrDefault(s => s.TenantId == t.Id);
                var owner = members.FirstOrDefault(m => m.TenantId == t.Id && m.Role.Name == "BusinessOwner")?.User.Email
                            ?? members.FirstOrDefault(m => m.TenantId == t.Id)?.User.Email
                            ?? "—";

                return new AdminTenantSummaryDto(
                    t.Id,
                    t.Name,
                    t.Slug,
                    t.BusinessType,
                    t.IsActive,
                    owner,
                    sub?.SubscriptionPlanId,
                    sub?.SubscriptionPlan.Name ?? "None",
                    sub?.Status.ToString() ?? "None",
                    sub?.EndDate,
                    channelCounts.GetValueOrDefault(t.Id, 0),
                    productCounts.GetValueOrDefault(t.Id, 0),
                    aiCounts.GetValueOrDefault(t.Id, 0),
                    t.CreatedAt);
            }).ToList();
        }
        finally
        {
            if (!prevBypass && prevTenant != Guid.Empty)
                _tenantContext.SetSystemTenantScope(prevTenant);
        }
    }

    public async Task<AdminTenantSummaryDto> UpdateTenantSubscriptionAsync(Guid tenantId, UpdateTenantSubscriptionRequest request, CancellationToken ct = default)
    {
        EnsureSuperAdmin();
        var prevTenant = _tenantContext.TenantId;
        var prevBypass = _tenantContext.BypassTenantFilter;
        _tenantContext.EnableBypass();

        try
        {
            var tenant = await _db.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId, ct)
                ?? throw new NotFoundException(nameof(Tenant), tenantId);

            var plan = await _db.SubscriptionPlans.FirstOrDefaultAsync(p => p.Id == request.SubscriptionPlanId, ct)
                ?? throw new NotFoundException(nameof(SubscriptionPlan), request.SubscriptionPlanId);

            if (!Enum.TryParse<SubscriptionStatus>(request.Status, true, out var status))
                throw new ValidationException($"Invalid subscription status '{request.Status}'.");

            tenant.IsActive = request.IsTenantActive;

            var sub = await _db.TenantSubscriptions.FirstOrDefaultAsync(s => s.TenantId == tenantId, ct);
            if (sub is null)
            {
                sub = new TenantSubscription
                {
                    TenantId = tenantId,
                    SubscriptionPlanId = plan.Id,
                    Status = status,
                    StartDate = DateTimeOffset.UtcNow,
                    EndDate = request.ExtendDays.HasValue ? DateTimeOffset.UtcNow.AddDays(request.ExtendDays.Value) : null
                };
                _db.TenantSubscriptions.Add(sub);
            }
            else
            {
                sub.SubscriptionPlanId = plan.Id;
                sub.Status = status;
                if (request.ExtendDays.HasValue && request.ExtendDays.Value > 0)
                {
                    var anchor = sub.EndDate.HasValue && sub.EndDate.Value > DateTimeOffset.UtcNow
                        ? sub.EndDate.Value
                        : DateTimeOffset.UtcNow;
                    sub.EndDate = anchor.AddDays(request.ExtendDays.Value);
                }
            }

            await _db.SaveChangesAsync(ct);

            var all = await GetTenantsAsync(ct);
            return all.First(x => x.TenantId == tenantId);
        }
        finally
        {
            if (!prevBypass && prevTenant != Guid.Empty)
                _tenantContext.SetSystemTenantScope(prevTenant);
        }
    }

    private void EnsureSuperAdmin()
    {
        if (!_tenantContext.IsPlatformSuperAdmin)
            throw new ForbiddenException("Platform Super Admin access required.");
    }

    private static SubscriptionPlanDto ToDto(SubscriptionPlan p)
    {
        List<string> features;
        try { features = JsonSerializer.Deserialize<List<string>>(p.FeaturesJson) ?? []; }
        catch { features = []; }

        return new SubscriptionPlanDto(
            p.Id, p.Name, p.Tagline, p.MonthlyPriceBdt,
            p.MaxChannels, p.MaxTeamMembers, p.MaxAiCredits, p.MaxProducts,
            p.AllowMarketingStudio, p.AllowContentScheduling,
            features, p.IsPopular, p.DisplayOrder, p.IsActive);
    }
}
