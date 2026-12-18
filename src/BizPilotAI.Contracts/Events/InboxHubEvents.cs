namespace BizPilotAI.Contracts.Events;

public static class InboxHubEvents
{
    public const string MessageReceived = "message.received";
    public const string MessageSent = "message.sent";
    public const string ConversationUpdated = "conversation.updated";
    public const string ConversationAssigned = "conversation.assigned";
    public const string ConversationResolved = "conversation.resolved";
    public const string AiStatusChanged = "ai.status.changed";
    public const string NotificationCreated = "notification.created";
}
