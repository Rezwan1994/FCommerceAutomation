using BizPilotAI.Domain.Common;
using BizPilotAI.Domain.Enums;

namespace BizPilotAI.Domain.Entities;

public class Customer : TenantEntity
{
    public string DisplayName { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }
    public string? District { get; set; }
    public string? Area { get; set; }
    public string LabelsJson { get; set; } = "[]";

    public ICollection<CustomerIdentity> Identities { get; set; } = new List<CustomerIdentity>();
    public ICollection<Conversation> Conversations { get; set; } = new List<Conversation>();
    public ICollection<Lead> Leads { get; set; } = new List<Lead>();
    public ICollection<Order> Orders { get; set; } = new List<Order>();
}

public class CustomerIdentity : TenantEntity
{
    public Guid CustomerId { get; set; }
    public ChannelType ChannelType { get; set; } = ChannelType.FacebookMessenger;
    public string ExternalUserId { get; set; } = string.Empty;
    public Guid ConnectedChannelId { get; set; }

    public Customer Customer { get; set; } = null!;
    public ConnectedChannel ConnectedChannel { get; set; } = null!;
}

public class Conversation : TenantEntity
{
    public Guid ConnectedChannelId { get; set; }
    public Guid CustomerId { get; set; }
    public string ExternalConversationId { get; set; } = string.Empty;
    public ConversationStatus Status { get; set; } = ConversationStatus.Open;
    public ConversationHandlingMode HandlingMode { get; set; } = ConversationHandlingMode.AiEnabled;
    public Guid? AssignedToUserId { get; set; }
    public int UnreadCount { get; set; }
    public string? LastMessagePreview { get; set; }
    public DateTimeOffset LastMessageAt { get; set; } = DateTimeOffset.UtcNow;

    public ConnectedChannel ConnectedChannel { get; set; } = null!;
    public Customer Customer { get; set; } = null!;
    public ICollection<Message> Messages { get; set; } = new List<Message>();
    public ICollection<ConversationNote> Notes { get; set; } = new List<ConversationNote>();
    public ICollection<ConversationAssignment> Assignments { get; set; } = new List<ConversationAssignment>();
}

public class Message : TenantEntity
{
    public Guid ConversationId { get; set; }
    public string? ExternalMessageId { get; set; }
    public MessageDirection Direction { get; set; }
    public MessageType MessageType { get; set; } = MessageType.Text;
    public string Content { get; set; } = string.Empty;
    public string? AttachmentUrl { get; set; }
    public MessageDeliveryStatus DeliveryStatus { get; set; } = MessageDeliveryStatus.Sent;
    public MessageSenderType SenderType { get; set; }
    public Guid? SenderUserId { get; set; }

    public Conversation Conversation { get; set; } = null!;
}

public class ConversationNote : TenantEntity
{
    public Guid ConversationId { get; set; }
    public Guid UserId { get; set; }
    public string Note { get; set; } = string.Empty;

    public Conversation Conversation { get; set; } = null!;
}

public class ConversationAssignment : TenantEntity
{
    public Guid ConversationId { get; set; }
    public Guid AssignedUserId { get; set; }
    public Guid AssignedByUserId { get; set; }
    public DateTimeOffset AssignedAt { get; set; } = DateTimeOffset.UtcNow;

    public Conversation Conversation { get; set; } = null!;
}
