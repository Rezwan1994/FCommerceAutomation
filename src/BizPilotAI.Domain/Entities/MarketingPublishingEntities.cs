using BizPilotAI.Domain.Common;
using BizPilotAI.Domain.Enums;

namespace BizPilotAI.Domain.Entities;

public class BrandProfile : TenantEntity
{
    public string BusinessName { get; set; } = string.Empty;
    public string Industry { get; set; } = "Fashion & Apparel";
    public string Description { get; set; } = string.Empty;
    public string TargetAudience { get; set; } = string.Empty;
    public string BrandVoice { get; set; } = "Friendly, trustworthy, modern Bangladeshi brand";
    public string DefaultLanguage { get; set; } = "Both";
    public string BrandColorsJson { get; set; } = "[\"#0F766E\",\"#F59E0B\"]";
    public string? LogoUrl { get; set; }
    public string? ContentGuidelines { get; set; }
}

public class MarketingCampaign : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public string Objective { get; set; } = string.Empty;
    public string TargetAudience { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";

    public ICollection<ContentPost> Posts { get; set; } = new List<ContentPost>();
}

public class ContentPost : TenantEntity
{
    public Guid? CampaignId { get; set; }
    public Guid? ProductId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Headline { get; set; }
    public string Caption { get; set; } = string.Empty;
    public string? CallToAction { get; set; }
    public string HashtagsJson { get; set; } = "[]";
    public string? ImagePrompt { get; set; }
    public string? CreativeUrl { get; set; }
    public ContentPlatform Platform { get; set; } = ContentPlatform.Facebook;
    public ContentStatus Status { get; set; } = ContentStatus.Draft;
    public Guid CreatedBy { get; set; }

    public MarketingCampaign? Campaign { get; set; }
    public ICollection<ContentApproval> Approvals { get; set; } = new List<ContentApproval>();
    public ICollection<ScheduledPost> ScheduledPosts { get; set; } = new List<ScheduledPost>();
}

public class ContentApproval : TenantEntity
{
    public Guid ContentPostId { get; set; }
    public Guid RequestedBy { get; set; }
    public Guid? ApprovedBy { get; set; }
    public ApprovalStatus Status { get; set; } = ApprovalStatus.Pending;
    public string? Comments { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }

    public ContentPost ContentPost { get; set; } = null!;
}

public class ScheduledPost : TenantEntity
{
    public Guid ContentPostId { get; set; }
    public Guid ConnectedChannelId { get; set; }
    public DateTimeOffset ScheduledAt { get; set; }
    public DateTimeOffset? PublishedAt { get; set; }
    public string? ExternalPostId { get; set; }
    public ContentStatus Status { get; set; } = ContentStatus.Scheduled;
    public int RetryCount { get; set; }
    public string? LastError { get; set; }

    public ContentPost ContentPost { get; set; } = null!;
    public ConnectedChannel ConnectedChannel { get; set; } = null!;
}
