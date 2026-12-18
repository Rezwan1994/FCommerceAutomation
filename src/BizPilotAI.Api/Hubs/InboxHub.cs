using BizPilotAI.Application.Abstractions;
using BizPilotAI.Contracts.Events;
using BizPilotAI.Contracts.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace BizPilotAI.Api.Hubs;

[Authorize]
public sealed class InboxHub : Hub
{
    public override async Task OnConnectedAsync()
    {
        var tenantId = Context.User?.FindFirst("tenant_id")?.Value;
        if (!string.IsNullOrWhiteSpace(tenantId))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, GetTenantGroup(tenantId));
        }
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var tenantId = Context.User?.FindFirst("tenant_id")?.Value;
        if (!string.IsNullOrWhiteSpace(tenantId))
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, GetTenantGroup(tenantId));
        }
        await base.OnDisconnectedAsync(exception);
    }

    public static string GetTenantGroup(Guid tenantId) => $"tenant:{tenantId:D}";
    public static string GetTenantGroup(string tenantId) => $"tenant:{tenantId}";
}

public sealed class SignalRRealtimeInboxNotifier : IRealtimeInboxNotifier
{
    private readonly IHubContext<InboxHub> _hubContext;

    public SignalRRealtimeInboxNotifier(IHubContext<InboxHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public Task NotifyMessageReceivedAsync(Guid tenantId, MessageDto message, ConversationListItemDto conversation, CancellationToken ct = default) =>
        _hubContext.Clients.Group(InboxHub.GetTenantGroup(tenantId))
            .SendAsync(InboxHubEvents.MessageReceived, new { message, conversation }, ct);

    public Task NotifyMessageSentAsync(Guid tenantId, MessageDto message, ConversationListItemDto conversation, CancellationToken ct = default) =>
        _hubContext.Clients.Group(InboxHub.GetTenantGroup(tenantId))
            .SendAsync(InboxHubEvents.MessageSent, new { message, conversation }, ct);

    public Task NotifyConversationUpdatedAsync(Guid tenantId, ConversationListItemDto conversation, CancellationToken ct = default) =>
        _hubContext.Clients.Group(InboxHub.GetTenantGroup(tenantId))
            .SendAsync(InboxHubEvents.ConversationUpdated, conversation, ct);

    public Task NotifyAiStatusChangedAsync(Guid tenantId, Guid conversationId, string handlingMode, CancellationToken ct = default) =>
        _hubContext.Clients.Group(InboxHub.GetTenantGroup(tenantId))
            .SendAsync(InboxHubEvents.AiStatusChanged, new { conversationId, handlingMode }, ct);
}
