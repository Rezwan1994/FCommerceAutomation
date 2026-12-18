using BizPilotAI.Domain.Common;
using BizPilotAI.Domain.Enums;

namespace BizPilotAI.Domain.Entities;

public class ConnectedChannel : TenantEntity
{
    public ChannelType ChannelType { get; set; } = ChannelType.FacebookMessenger;
    public string ExternalAccountId { get; set; } = string.Empty;
    public string AccountName { get; set; } = string.Empty;
    public ConnectionStatus ConnectionStatus { get; set; } = ConnectionStatus.Connected;
    public bool WebhookSubscribed { get; set; }
    public DateTimeOffset ConnectedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? DisconnectedAt { get; set; }

    public ChannelCredential? Credential { get; set; }
    public ICollection<Conversation> Conversations { get; set; } = new List<Conversation>();
}

public class ChannelCredential : BaseEntity
{
    public Guid ConnectedChannelId { get; set; }
    public string EncryptedAccessToken { get; set; } = string.Empty;
    public DateTimeOffset? TokenExpiresAt { get; set; }
    public string EncryptionKeyVersion { get; set; } = "v1";
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ConnectedChannel ConnectedChannel { get; set; } = null!;
}

public class WebhookEvent : BaseEntity
{
    public Guid? TenantId { get; set; }
    public Guid? ConnectedChannelId { get; set; }
    public string Provider { get; set; } = "meta";
    public string EventKey { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty;
    public string PayloadJson { get; set; } = "{}";
    public WebhookProcessingStatus ProcessingStatus { get; set; } = WebhookProcessingStatus.Pending;
    public DateTimeOffset ReceivedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ProcessedAt { get; set; }
    public int RetryCount { get; set; }
    public string? LastError { get; set; }
    public string? CorrelationId { get; set; }
}
