using BizPilotAI.Domain.Common;
using BizPilotAI.Domain.Enums;

namespace BizPilotAI.Domain.Entities;

public class SubscriptionPlan : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Tagline { get; set; } = string.Empty;
    public decimal MonthlyPriceBdt { get; set; }
    public int MaxChannels { get; set; }
    public int MaxTeamMembers { get; set; }
    public int MaxAiCredits { get; set; }
    public int MaxProducts { get; set; }
    public bool AllowMarketingStudio { get; set; } = true;
    public bool AllowContentScheduling { get; set; } = true;
    public string FeaturesJson { get; set; } = "[]";
    public bool IsPopular { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

public class TenantSubscription : TenantEntity
{
    public Guid SubscriptionPlanId { get; set; }
    public SubscriptionStatus Status { get; set; } = SubscriptionStatus.Active;
    public DateTimeOffset StartDate { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? EndDate { get; set; }

    public SubscriptionPlan SubscriptionPlan { get; set; } = null!;
}

public class UsageRecord : TenantEntity
{
    public string UsageType { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitCost { get; set; }
    public string? ReferenceId { get; set; }
}

public class AuditLog : TenantEntity
{
    public Guid? UserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string MetadataJson { get; set; } = "{}";
}

public class AutomationRule : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public AutomationTriggerType TriggerType { get; set; }
    public string ConditionsJson { get; set; } = "{}";
    public string ActionsJson { get; set; } = "[]";
    public bool IsEnabled { get; set; } = true;
}

public class OutboxMessage : BaseEntity
{
    public Guid? TenantId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string PayloadJson { get; set; } = "{}";
    public OutboxStatus Status { get; set; } = OutboxStatus.Pending;
    public int RetryCount { get; set; }
    public DateTimeOffset? ProcessedAt { get; set; }
    public string? LastError { get; set; }
}

public class Notification : TenantEntity
{
    public Guid? UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string Category { get; set; } = "System";
    public bool IsRead { get; set; }
}
