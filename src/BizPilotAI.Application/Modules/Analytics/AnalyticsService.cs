using BizPilotAI.Application.Abstractions;
using BizPilotAI.Contracts.Requests;
using BizPilotAI.Contracts.Responses;
using BizPilotAI.Domain.Constants;
using BizPilotAI.Domain.Entities;
using BizPilotAI.Domain.Enums;
using BizPilotAI.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace BizPilotAI.Application.Modules.Analytics;

public sealed class AnalyticsService
{
    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenantContext;

    public AnalyticsService(IApplicationDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<AnalyticsOverviewDto> GetOverviewAsync(CancellationToken ct = default)
    {
        var totalConversations = await _db.Conversations.CountAsync(ct);
        var openConversations = await _db.Conversations.CountAsync(c => c.Status == ConversationStatus.Open, ct);
        var aiHandled = await _db.Conversations.CountAsync(c => c.HandlingMode == ConversationHandlingMode.AiEnabled, ct);
        var humanHandled = await _db.Conversations.CountAsync(c => c.HandlingMode != ConversationHandlingMode.AiEnabled, ct);

        var leadsGenerated = await _db.Leads.CountAsync(ct);
        var ordersCreated = await _db.Orders.CountAsync(ct);
        var totalOrderValue = await _db.Orders.Where(o => o.Status != OrderStatus.Cancelled).SumAsync(o => (decimal?)o.TotalAmount, ct) ?? 0m;

        var totalProducts = await _db.Products.CountAsync(ct);
        var lowStockVariants = await _db.Inventories.CountAsync(i => i.AvailableQuantity <= i.LowStockThreshold, ct);

        var totalAiRequests = await _db.AiUsageLogs.CountAsync(ct);
        var totalAiTokens = await _db.AiUsageLogs.SumAsync(u => (int?)(u.InputTokens + u.OutputTokens), ct) ?? 0;
        var estimatedAiCost = await _db.AiUsageLogs.SumAsync(u => (decimal?)u.EstimatedCost, ct) ?? 0m;

        var marketingDrafts = await _db.ContentPosts.CountAsync(p => p.Status == ContentStatus.Draft || p.Status == ContentStatus.PendingApproval, ct);
        var publishedPosts = await _db.ContentPosts.CountAsync(p => p.Status == ContentStatus.Published, ct);
        var failedPublishing = await _db.ScheduledPosts.CountAsync(s => s.Status == ContentStatus.Failed, ct);

        var sub = await _db.TenantSubscriptions.Include(s => s.SubscriptionPlan).FirstOrDefaultAsync(ct);
        var channelsUsed = await _db.ConnectedChannels.CountAsync(c => c.ConnectionStatus == ConnectionStatus.Connected, ct);
        var membersUsed = await _db.TenantMembers.CountAsync(m => m.Status == TenantMemberStatus.Active, ct);
        var monthStart = new DateTimeOffset(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, TimeSpan.Zero);
        var monthlyAiCredits = await _db.AiUsageLogs.CountAsync(u => u.CreatedAt >= monthStart, ct);

        var subDto = new SubscriptionUsageDto(
            sub?.SubscriptionPlan.Name ?? "Starter",
            sub?.SubscriptionPlan.MonthlyPriceBdt ?? 499m,
            channelsUsed, sub?.SubscriptionPlan.MaxChannels ?? 1,
            membersUsed, sub?.SubscriptionPlan.MaxTeamMembers ?? 1,
            totalProducts, sub?.SubscriptionPlan.MaxProducts ?? 100,
            monthlyAiCredits, sub?.SubscriptionPlan.MaxAiCredits ?? 500,
            sub?.Status.ToString() ?? "Active",
            sub?.EndDate);

        return new AnalyticsOverviewDto(
            totalConversations, openConversations, aiHandled, humanHandled,
            leadsGenerated, ordersCreated, totalOrderValue, totalProducts,
            lowStockVariants, totalAiRequests, totalAiTokens, estimatedAiCost,
            marketingDrafts, publishedPosts, failedPublishing, subDto);
    }

    public async Task<List<AutomationRuleDto>> GetAutomationRulesAsync(CancellationToken ct = default)
    {
        var rules = await _db.AutomationRules.OrderByDescending(r => r.CreatedAt).ToListAsync(ct);
        return rules.Select(r => new AutomationRuleDto(
            r.Id, r.Name, r.TriggerType.ToString(), r.ConditionsJson, r.ActionsJson, r.IsEnabled, r.CreatedAt)).ToList();
    }

    public async Task<AutomationRuleDto> CreateAutomationRuleAsync(CreateAutomationRuleRequest request, CancellationToken ct = default)
    {
        if (!_tenantContext.HasPermission(Permissions.WorkspaceManage))
            throw new ForbiddenException();

        if (!Enum.TryParse<AutomationTriggerType>(request.TriggerType, true, out var trigger))
            throw new ValidationException($"Unsupported automation trigger '{request.TriggerType}'.");

        var rule = new AutomationRule
        {
            TenantId = _tenantContext.TenantId,
            Name = request.Name.Trim(),
            TriggerType = trigger,
            ConditionsJson = string.IsNullOrWhiteSpace(request.ConditionsJson) ? "{}" : request.ConditionsJson,
            ActionsJson = string.IsNullOrWhiteSpace(request.ActionsJson) ? "[]" : request.ActionsJson,
            IsEnabled = request.IsEnabled
        };
        _db.AutomationRules.Add(rule);
        await _db.SaveChangesAsync(ct);

        return new AutomationRuleDto(rule.Id, rule.Name, rule.TriggerType.ToString(), rule.ConditionsJson, rule.ActionsJson, rule.IsEnabled, rule.CreatedAt);
    }
}
