namespace BizPilotAI.Domain.Enums;

public enum TenantMemberStatus
{
    Active,
    Invited,
    Suspended
}

public enum ChannelType
{
    FacebookMessenger,
    FacebookPage,
    InstagramDm,
    WhatsApp
}

public enum ConnectionStatus
{
    Connected,
    Disconnected,
    TokenExpired,
    Error
}

public enum WebhookProcessingStatus
{
    Pending,
    Processing,
    Processed,
    Failed,
    DeadLetter
}

public enum ConversationStatus
{
    Open,
    Pending,
    Resolved,
    Archived
}

public enum ConversationHandlingMode
{
    AiEnabled,
    AiPaused,
    HumanHandling
}

public enum MessageDirection
{
    Inbound,
    Outbound
}

public enum MessageType
{
    Text,
    Image,
    File,
    Audio,
    Video,
    System
}

public enum MessageSenderType
{
    Customer,
    Agent,
    Ai,
    System
}

public enum MessageDeliveryStatus
{
    Pending,
    Sent,
    Delivered,
    Read,
    Failed
}

public enum KnowledgeSourceType
{
    Faq,
    Pdf,
    Docx,
    Csv,
    Text,
    Catalog,
    Url
}

public enum KnowledgeProcessingStatus
{
    Pending,
    Processing,
    Ready,
    Failed
}

public enum InventoryTransactionType
{
    InitialStock,
    Restock,
    Sale,
    Reservation,
    Release,
    Adjustment,
    CsvImport
}

public enum LeadStatus
{
    New,
    Contacted,
    Interested,
    Converted,
    Lost
}

public enum OrderStatus
{
    Pending,
    Confirmed,
    Processing,
    Shipped,
    Delivered,
    Cancelled
}

public enum PaymentMethod
{
    Cod,
    Bkash,
    Nagad,
    BankTransfer,
    Card
}

public enum PaymentStatus
{
    Unpaid,
    PendingVerification,
    Paid,
    Refunded
}

public enum ContentPlatform
{
    Facebook,
    Instagram
}

public enum ContentStatus
{
    Draft,
    PendingApproval,
    Approved,
    Scheduled,
    Publishing,
    Published,
    Failed,
    Cancelled
}

public enum ApprovalStatus
{
    Pending,
    Approved,
    Rejected
}

public enum AutomationTriggerType
{
    NewMessengerMessage,
    NewLeadCreated,
    NewOrderCreated,
    InventoryLow,
    ConversationAssigned
}

public enum SubscriptionStatus
{
    Active,
    Trial,
    PastDue,
    Cancelled,
    Suspended
}

public enum OutboxStatus
{
    Pending,
    Processing,
    Processed,
    Failed
}
