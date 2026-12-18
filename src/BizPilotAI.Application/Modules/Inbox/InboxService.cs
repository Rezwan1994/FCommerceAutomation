using System.Text.Json;
using BizPilotAI.Application.Abstractions;
using BizPilotAI.Application.Modules.AI;
using BizPilotAI.Application.Modules.Integrations;
using BizPilotAI.Application.Modules.Orders;
using BizPilotAI.Contracts.Requests;
using BizPilotAI.Contracts.Responses;
using BizPilotAI.Domain.Constants;
using BizPilotAI.Domain.Entities;
using BizPilotAI.Domain.Enums;
using BizPilotAI.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace BizPilotAI.Application.Modules.Inbox;

public sealed class InboxService
{
    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IntegrationService _integrations;
    private readonly IMetaGraphClient _meta;
    private readonly IRealtimeInboxNotifier _realtime;
    private readonly AiAgentOrchestrator _ai;

    public InboxService(
        IApplicationDbContext db,
        ITenantContext tenantContext,
        IntegrationService integrations,
        IMetaGraphClient meta,
        IRealtimeInboxNotifier realtime,
        AiAgentOrchestrator ai)
    {
        _db = db;
        _tenantContext = tenantContext;
        _integrations = integrations;
        _meta = meta;
        _realtime = realtime;
        _ai = ai;
    }

    public async Task<List<ConversationListItemDto>> GetConversationsAsync(
        string? search = null,
        string? status = null,
        string? filter = null,
        CancellationToken ct = default)
    {
        var q = _db.Conversations
            .Include(c => c.Customer)
            .Include(c => c.ConnectedChannel)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<ConversationStatus>(status, true, out var st))
            q = q.Where(c => c.Status == st);

        if (string.Equals(filter, "mine", StringComparison.OrdinalIgnoreCase))
            q = q.Where(c => c.AssignedToUserId == _tenantContext.UserId);
        else if (string.Equals(filter, "unassigned", StringComparison.OrdinalIgnoreCase))
            q = q.Where(c => c.AssignedToUserId == null);

        var items = await q.OrderByDescending(c => c.LastMessageAt).Take(100).ToListAsync(ct);

        if (!string.IsNullOrWhiteSpace(search))
        {
            items = items.Where(c =>
                c.Customer.DisplayName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                (c.Customer.PhoneNumber?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (c.LastMessagePreview?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
        }

        var assignedIds = items.Where(c => c.AssignedToUserId.HasValue).Select(c => c.AssignedToUserId!.Value).Distinct().ToList();
        var userNames = assignedIds.Count > 0
            ? await _db.Users.Where(u => assignedIds.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.FullName, ct)
            : new Dictionary<Guid, string>();

        return items.Select(c => ToListItemDto(c, userNames)).ToList();
    }

    public async Task<ConversationDetailDto> GetConversationDetailAsync(Guid conversationId, CancellationToken ct = default)
    {
        var conv = await _db.Conversations
            .Include(c => c.Customer)
            .Include(c => c.ConnectedChannel)
            .Include(c => c.Messages.OrderBy(m => m.CreatedAt))
            .Include(c => c.Notes.OrderBy(n => n.CreatedAt))
            .FirstOrDefaultAsync(c => c.Id == conversationId, ct)
            ?? throw new NotFoundException(nameof(Conversation), conversationId);

        if (conv.UnreadCount > 0)
        {
            conv.UnreadCount = 0;
            await _db.SaveChangesAsync(ct);
        }

        var userIds = conv.Notes.Select(n => n.UserId)
            .Concat(conv.AssignedToUserId.HasValue ? [conv.AssignedToUserId.Value] : [])
            .Distinct().ToList();
        var userNames = userIds.Count > 0
            ? await _db.Users.Where(u => userIds.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.FullName, ct)
            : new Dictionary<Guid, string>();

        var orders = await _db.Orders
            .Include(o => o.Customer)
            .Include(o => o.Items)
            .Where(o => o.CustomerId == conv.CustomerId)
            .OrderByDescending(o => o.CreatedAt)
            .Take(5)
            .ToListAsync(ct);

        return new ConversationDetailDto(
            ToListItemDto(conv, userNames),
            conv.Messages.Select(ToMessageDto).ToList(),
            conv.Notes.Select(n => new ConversationNoteDto(
                n.Id, n.ConversationId, n.UserId,
                userNames.TryGetValue(n.UserId, out var name) ? name : "System",
                n.Note, n.CreatedAt)).ToList(),
            orders.Select(OrderService.ToDto).ToList());
    }

    public async Task<List<MessageDto>> GetMessagesAsync(Guid conversationId, CancellationToken ct = default)
    {
        var exists = await _db.Conversations.AnyAsync(c => c.Id == conversationId, ct);
        if (!exists) throw new NotFoundException(nameof(Conversation), conversationId);

        var msgs = await _db.Messages
            .Where(m => m.ConversationId == conversationId)
            .OrderBy(m => m.CreatedAt)
            .ToListAsync(ct);

        return msgs.Select(ToMessageDto).ToList();
    }

    public async Task<MessageDto> SendAgentMessageAsync(Guid conversationId, SendMessageRequest request, CancellationToken ct = default)
    {
        if (!_tenantContext.HasPermission(Permissions.InboxReply))
            throw new ForbiddenException();

        var conv = await _db.Conversations
            .Include(c => c.Customer)
            .Include(c => c.ConnectedChannel)
            .FirstOrDefaultAsync(c => c.Id == conversationId, ct)
            ?? throw new NotFoundException(nameof(Conversation), conversationId);

        // Human takeover: automatically switch to HumanHandling so AI never replies simultaneously
        if (conv.HandlingMode == ConversationHandlingMode.AiEnabled)
        {
            conv.HandlingMode = ConversationHandlingMode.HumanHandling;
        }

        var identity = await _db.CustomerIdentities
            .FirstOrDefaultAsync(ci => ci.CustomerId == conv.CustomerId && ci.ConnectedChannelId == conv.ConnectedChannelId, ct);

        string? externalMsgId = null;
        var deliveryStatus = MessageDeliveryStatus.Sent;

        if (identity is not null && conv.ConnectedChannel.ConnectionStatus == ConnectionStatus.Connected)
        {
            try
            {
                var (_, pageToken) = await _integrations.GetChannelWithDecryptedTokenAsync(conv.ConnectedChannelId, ct);
                var sendRes = await _meta.SendMessengerTextAsync(pageToken, identity.ExternalUserId, request.Content.Trim(), ct);
                externalMsgId = sendRes.ExternalMessageId;
                deliveryStatus = sendRes.Success ? MessageDeliveryStatus.Sent : MessageDeliveryStatus.Failed;
            }
            catch
            {
                deliveryStatus = MessageDeliveryStatus.Failed;
            }
        }

        var msgType = Enum.TryParse<MessageType>(request.MessageType, true, out var mt) ? mt : MessageType.Text;
        var msg = new Message
        {
            TenantId = _tenantContext.TenantId,
            ConversationId = conv.Id,
            ExternalMessageId = externalMsgId,
            Direction = MessageDirection.Outbound,
            MessageType = msgType,
            Content = request.Content.Trim(),
            AttachmentUrl = request.AttachmentUrl,
            DeliveryStatus = deliveryStatus,
            SenderType = MessageSenderType.Agent,
            SenderUserId = _tenantContext.UserId
        };
        _db.Messages.Add(msg);

        conv.LastMessagePreview = msg.Content.Length > 120 ? msg.Content[..120] + "..." : msg.Content;
        conv.LastMessageAt = DateTimeOffset.UtcNow;
        conv.UnreadCount = 0;

        await _db.SaveChangesAsync(ct);

        var msgDto = ToMessageDto(msg);
        var summaryDto = ToListItemDto(conv, new Dictionary<Guid, string>());
        await _realtime.NotifyMessageSentAsync(_tenantContext.TenantId, msgDto, summaryDto, ct);
        await _realtime.NotifyAiStatusChangedAsync(_tenantContext.TenantId, conv.Id, conv.HandlingMode.ToString(), ct);

        return msgDto;
    }

    public async Task<ConversationListItemDto> PauseAiAsync(Guid conversationId, CancellationToken ct = default)
    {
        if (!_tenantContext.HasPermission(Permissions.InboxReply))
            throw new ForbiddenException();

        var conv = await _db.Conversations.Include(c => c.Customer).Include(c => c.ConnectedChannel)
            .FirstOrDefaultAsync(c => c.Id == conversationId, ct)
            ?? throw new NotFoundException(nameof(Conversation), conversationId);

        conv.HandlingMode = ConversationHandlingMode.AiPaused;
        await _db.SaveChangesAsync(ct);
        await _realtime.NotifyAiStatusChangedAsync(_tenantContext.TenantId, conv.Id, conv.HandlingMode.ToString(), ct);

        return ToListItemDto(conv, new Dictionary<Guid, string>());
    }

    public async Task<ConversationListItemDto> ResumeAiAsync(Guid conversationId, CancellationToken ct = default)
    {
        if (!_tenantContext.HasPermission(Permissions.InboxReply))
            throw new ForbiddenException();

        var conv = await _db.Conversations.Include(c => c.Customer).Include(c => c.ConnectedChannel)
            .FirstOrDefaultAsync(c => c.Id == conversationId, ct)
            ?? throw new NotFoundException(nameof(Conversation), conversationId);

        conv.HandlingMode = ConversationHandlingMode.AiEnabled;
        await _db.SaveChangesAsync(ct);
        await _realtime.NotifyAiStatusChangedAsync(_tenantContext.TenantId, conv.Id, conv.HandlingMode.ToString(), ct);

        return ToListItemDto(conv, new Dictionary<Guid, string>());
    }

    public async Task<ConversationListItemDto> AssignConversationAsync(Guid conversationId, AssignConversationRequest request, CancellationToken ct = default)
    {
        if (!_tenantContext.HasPermission(Permissions.InboxAssign))
            throw new ForbiddenException();

        var conv = await _db.Conversations.Include(c => c.Customer).Include(c => c.ConnectedChannel)
            .FirstOrDefaultAsync(c => c.Id == conversationId, ct)
            ?? throw new NotFoundException(nameof(Conversation), conversationId);

        var isMember = await _db.TenantMembers.AnyAsync(m => m.UserId == request.AssignedToUserId, ct);
        if (!isMember) throw new ValidationException("Assigned user is not a member of this workspace.");

        conv.AssignedToUserId = request.AssignedToUserId;
        _db.ConversationAssignments.Add(new ConversationAssignment
        {
            TenantId = _tenantContext.TenantId,
            ConversationId = conv.Id,
            AssignedUserId = request.AssignedToUserId,
            AssignedByUserId = _tenantContext.UserId
        });

        await _db.SaveChangesAsync(ct);
        var dto = ToListItemDto(conv, new Dictionary<Guid, string>());
        await _realtime.NotifyConversationUpdatedAsync(_tenantContext.TenantId, dto, ct);
        return dto;
    }

    public async Task<ConversationListItemDto> UpdateStatusAsync(Guid conversationId, UpdateConversationStatusRequest request, CancellationToken ct = default)
    {
        if (!_tenantContext.HasPermission(Permissions.InboxReply))
            throw new ForbiddenException();

        var conv = await _db.Conversations.Include(c => c.Customer).Include(c => c.ConnectedChannel)
            .FirstOrDefaultAsync(c => c.Id == conversationId, ct)
            ?? throw new NotFoundException(nameof(Conversation), conversationId);

        if (!Enum.TryParse<ConversationStatus>(request.Status, true, out var status))
            throw new ValidationException($"Invalid conversation status '{request.Status}'.");

        conv.Status = status;
        await _db.SaveChangesAsync(ct);
        var dto = ToListItemDto(conv, new Dictionary<Guid, string>());
        await _realtime.NotifyConversationUpdatedAsync(_tenantContext.TenantId, dto, ct);
        return dto;
    }

    public async Task<ConversationNoteDto> AddNoteAsync(Guid conversationId, AddConversationNoteRequest request, CancellationToken ct = default)
    {
        if (!_tenantContext.HasPermission(Permissions.InboxReply))
            throw new ForbiddenException();

        var exists = await _db.Conversations.AnyAsync(c => c.Id == conversationId, ct);
        if (!exists) throw new NotFoundException(nameof(Conversation), conversationId);

        var note = new ConversationNote
        {
            TenantId = _tenantContext.TenantId,
            ConversationId = conversationId,
            UserId = _tenantContext.UserId,
            Note = request.Note.Trim()
        };
        _db.ConversationNotes.Add(note);
        await _db.SaveChangesAsync(ct);

        var author = await _db.Users.Where(u => u.Id == _tenantContext.UserId).Select(u => u.FullName).FirstOrDefaultAsync(ct) ?? "Agent";
        return new ConversationNoteDto(note.Id, note.ConversationId, note.UserId, author, note.Note, note.CreatedAt);
    }

    public async Task<AiTestResponse> GetAiSuggestionAsync(Guid conversationId, CancellationToken ct = default)
    {
        var conv = await _db.Conversations.FirstOrDefaultAsync(c => c.Id == conversationId, ct)
            ?? throw new NotFoundException(nameof(Conversation), conversationId);

        var lastInbound = await _db.Messages
            .Where(m => m.ConversationId == conversationId && m.Direction == MessageDirection.Inbound)
            .OrderByDescending(m => m.CreatedAt)
            .FirstOrDefaultAsync(ct);

        var prompt = lastInbound?.Content ?? "Hello";
        return await _ai.GenerateReplyAsync(prompt, conversationId: conversationId, customerId: conv.CustomerId, ct: ct);
    }

    public static ConversationListItemDto ToListItemDto(Conversation c, IDictionary<Guid, string> userNames)
    {
        List<string> labels;
        try { labels = JsonSerializer.Deserialize<List<string>>(c.Customer.LabelsJson) ?? []; }
        catch { labels = []; }

        return new ConversationListItemDto(
            c.Id,
            c.ConnectedChannelId,
            c.ConnectedChannel?.AccountName ?? "Messenger",
            new CustomerSummaryDto(c.Customer.Id, c.Customer.DisplayName, c.Customer.PhoneNumber, c.Customer.Email, c.Customer.District, c.Customer.Area, labels),
            c.Status.ToString(),
            c.HandlingMode.ToString(),
            c.AssignedToUserId,
            c.AssignedToUserId.HasValue && userNames.TryGetValue(c.AssignedToUserId.Value, out var name) ? name : null,
            c.UnreadCount,
            c.LastMessagePreview,
            c.LastMessageAt);
    }

    public static MessageDto ToMessageDto(Message m) => new(
        m.Id, m.ConversationId, m.ExternalMessageId, m.Direction.ToString(),
        m.MessageType.ToString(), m.Content, m.AttachmentUrl, m.DeliveryStatus.ToString(),
        m.SenderType.ToString(), m.SenderUserId, m.CreatedAt);
}
