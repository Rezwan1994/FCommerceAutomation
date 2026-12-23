using System.Text.Json;
using BizPilotAI.Application.Abstractions;
using BizPilotAI.Application.Modules.AI;
using BizPilotAI.Application.Modules.Inbox;
using BizPilotAI.Application.Modules.Integrations;
using BizPilotAI.Domain.Entities;
using BizPilotAI.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BizPilotAI.Application.Modules.Messaging;

/// <summary>
/// Processes persisted WebhookEvents asynchronously: establishes tenant context,
/// upserts customer/conversation, saves inbound message, triggers AI Agent when enabled,
/// sends outgoing Meta reply, and pushes SignalR real-time inbox notifications.
/// </summary>
public sealed class WebhookProcessorService
{
    private readonly IApplicationDbContext _db;
    private readonly IMutableTenantContext _tenantContext;
    private readonly IntegrationService _integrations;
    private readonly IMetaGraphClient _meta;
    private readonly AiAgentOrchestrator _ai;
    private readonly IRealtimeInboxNotifier _realtime;
    private readonly ILogger<WebhookProcessorService> _logger;

    public WebhookProcessorService(
        IApplicationDbContext db,
        IMutableTenantContext tenantContext,
        IntegrationService integrations,
        IMetaGraphClient meta,
        AiAgentOrchestrator ai,
        IRealtimeInboxNotifier realtime,
        ILogger<WebhookProcessorService> logger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _integrations = integrations;
        _meta = meta;
        _ai = ai;
        _realtime = realtime;
        _logger = logger;
    }

    public async Task<int> ProcessPendingBatchAsync(int batchSize = 20, CancellationToken ct = default)
    {
        _tenantContext.EnableBypass();
        var pending = await _db.WebhookEvents
            .Where(e => e.ProcessingStatus == WebhookProcessingStatus.Pending ||
                        (e.ProcessingStatus == WebhookProcessingStatus.Failed && e.RetryCount < 3))
            .OrderBy(e => e.ReceivedAt)
            .Take(batchSize)
            .ToListAsync(ct);

        var processedCount = 0;
        foreach (var evt in pending)
        {
            await ProcessSingleEventAsync(evt, ct);
            processedCount++;
        }

        return processedCount;
    }

    public async Task ProcessEventByIdAsync(Guid webhookEventId, CancellationToken ct = default)
    {
        _tenantContext.EnableBypass();
        var evt = await _db.WebhookEvents.FirstOrDefaultAsync(e => e.Id == webhookEventId, ct);
        if (evt is not null)
        {
            await ProcessSingleEventAsync(evt, ct);
        }
    }

    private async Task ProcessSingleEventAsync(WebhookEvent evt, CancellationToken ct)
    {
        try
        {
            evt.ProcessingStatus = WebhookProcessingStatus.Processing;
            await _db.SaveChangesAsync(ct);

            if (evt.TenantId is null || evt.ConnectedChannelId is null)
            {
                evt.ProcessingStatus = WebhookProcessingStatus.Processed;
                evt.ProcessedAt = DateTimeOffset.UtcNow;
                await _db.SaveChangesAsync(ct);
                return;
            }

            if (evt.EventType is not ("messenger.message" or "messenger.postback"))
            {
                evt.ProcessingStatus = WebhookProcessingStatus.Processed;
                evt.ProcessedAt = DateTimeOffset.UtcNow;
                await _db.SaveChangesAsync(ct);
                return;
            }

            using var doc = JsonDocument.Parse(evt.PayloadJson);
            var root = doc.RootElement;

            JsonElement msgObj = default;
            var hasMessageObj = root.TryGetProperty("message", out msgObj);

            // Ignore echo messages sent by the page itself
            if (hasMessageObj &&
                msgObj.TryGetProperty("is_echo", out var isEcho) &&
                isEcho.ValueKind == JsonValueKind.True)
            {
                evt.ProcessingStatus = WebhookProcessingStatus.Processed;
                evt.ProcessedAt = DateTimeOffset.UtcNow;
                await _db.SaveChangesAsync(ct);
                return;
            }

            var senderId = root.GetProperty("sender").GetProperty("id").GetString() ?? "unknown_sender";
            var senderName = root.GetProperty("sender").TryGetProperty("name", out var sn) && sn.ValueKind == JsonValueKind.String
                ? sn.GetString()!
                : $"Messenger User {senderId[^Math.Min(4, senderId.Length)..]}";

            string? externalMid = null;
            var text = "";
            string? attachmentUrl = null;
            var msgType = MessageType.Text;

            if (evt.EventType == "messenger.postback" && root.TryGetProperty("postback", out var postbackObj))
            {
                var pbPayload = postbackObj.TryGetProperty("payload", out var pbP) ? pbP.GetString() ?? "" : "";
                var pbTitle = postbackObj.TryGetProperty("title", out var pbT) ? pbT.GetString() ?? "" : "";
                externalMid = postbackObj.TryGetProperty("mid", out var pbMid) ? pbMid.GetString() : null;
                text = pbPayload.StartsWith("ORDER:", StringComparison.OrdinalIgnoreCase)
                    ? $"I want to order: {pbPayload[6..].Trim()}"
                    : (!string.IsNullOrWhiteSpace(pbTitle) ? pbTitle : pbPayload);
            }
            else if (hasMessageObj)
            {
                externalMid = msgObj.TryGetProperty("mid", out var midProp) ? midProp.GetString() : null;
                text = msgObj.TryGetProperty("text", out var textProp) ? textProp.GetString() ?? "" : "";

                if (msgObj.TryGetProperty("attachments", out var atts) && atts.ValueKind == JsonValueKind.Array && atts.GetArrayLength() > 0)
                {
                    var firstAtt = atts[0];
                    var attType = firstAtt.TryGetProperty("type", out var tProp) ? tProp.GetString() : "file";
                    msgType = attType == "image" ? MessageType.Image : MessageType.File;
                    if (firstAtt.TryGetProperty("payload", out var payloadProp) && payloadProp.TryGetProperty("url", out var urlProp))
                        attachmentUrl = urlProp.GetString();
                    if (string.IsNullOrWhiteSpace(text))
                        text = $"[{msgType} attachment]";
                }
            }

            if (string.IsNullOrWhiteSpace(text) && string.IsNullOrWhiteSpace(attachmentUrl))
            {
                evt.ProcessingStatus = WebhookProcessingStatus.Processed;
                evt.ProcessedAt = DateTimeOffset.UtcNow;
                await _db.SaveChangesAsync(ct);
                return;
            }

            // Switch to strict Tenant scope for all business entity operations!
            _tenantContext.SetSystemTenantScope(evt.TenantId.Value);

            // Idempotency check on ExternalMessageId
            if (!string.IsNullOrWhiteSpace(externalMid) &&
                await _db.Messages.AnyAsync(m => m.ExternalMessageId == externalMid, ct))
            {
                _tenantContext.EnableBypass();
                evt.ProcessingStatus = WebhookProcessingStatus.Processed;
                evt.ProcessedAt = DateTimeOffset.UtcNow;
                await _db.SaveChangesAsync(ct);
                return;
            }

            var channel = await _db.ConnectedChannels.FirstOrDefaultAsync(c => c.Id == evt.ConnectedChannelId.Value, ct);
            if (channel is null)
            {
                _tenantContext.EnableBypass();
                evt.ProcessingStatus = WebhookProcessingStatus.DeadLetter;
                evt.LastError = "Connected channel not found.";
                await _db.SaveChangesAsync(ct);
                return;
            }

            // Resolve or create CustomerIdentity + Customer
            var identity = await _db.CustomerIdentities
                .Include(ci => ci.Customer)
                .FirstOrDefaultAsync(ci =>
                    ci.ChannelType == ChannelType.FacebookMessenger &&
                    ci.ConnectedChannelId == channel.Id &&
                    ci.ExternalUserId == senderId, ct);

            Customer customer;
            if (identity is null)
            {
                if (!root.GetProperty("sender").TryGetProperty("name", out _))
                {
                    try
                    {
                        var (_, pageToken) = await _integrations.GetChannelWithDecryptedTokenAsync(channel.Id, ct);
                        var resolvedName = await _meta.GetMessengerUserNameAsync(pageToken, senderId, ct);
                        if (!string.IsNullOrWhiteSpace(resolvedName))
                            senderName = resolvedName;
                    }
                    catch { /* fallback to Messenger User XXXX */ }
                }

                customer = new Customer
                {
                    TenantId = evt.TenantId.Value,
                    DisplayName = senderName
                };
                _db.Customers.Add(customer);
                identity = new CustomerIdentity
                {
                    TenantId = evt.TenantId.Value,
                    CustomerId = customer.Id,
                    ConnectedChannelId = channel.Id,
                    ChannelType = ChannelType.FacebookMessenger,
                    ExternalUserId = senderId
                };
                _db.CustomerIdentities.Add(identity);
            }
            else
            {
                customer = identity.Customer;
                if (customer.DisplayName.StartsWith("Messenger User ", StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        var (_, pageToken) = await _integrations.GetChannelWithDecryptedTokenAsync(channel.Id, ct);
                        var resolvedName = await _meta.GetMessengerUserNameAsync(pageToken, senderId, ct);
                        if (!string.IsNullOrWhiteSpace(resolvedName))
                            customer.DisplayName = resolvedName;
                    }
                    catch { /* keep existing display name */ }
                }
            }

            // Resolve or create Conversation
            var conv = await _db.Conversations
                .Include(c => c.Customer)
                .Include(c => c.ConnectedChannel)
                .FirstOrDefaultAsync(c => c.ConnectedChannelId == channel.Id && c.CustomerId == customer.Id, ct);

            if (conv is null)
            {
                conv = new Conversation
                {
                    TenantId = evt.TenantId.Value,
                    ConnectedChannelId = channel.Id,
                    CustomerId = customer.Id,
                    ExternalConversationId = $"{channel.ExternalAccountId}:{senderId}",
                    Status = ConversationStatus.Open,
                    HandlingMode = ConversationHandlingMode.AiEnabled,
                    ConnectedChannel = channel,
                    Customer = customer
                };
                _db.Conversations.Add(conv);
            }

            var inboundMsg = new Message
            {
                TenantId = evt.TenantId.Value,
                ConversationId = conv.Id,
                ExternalMessageId = externalMid,
                Direction = MessageDirection.Inbound,
                MessageType = msgType,
                Content = text,
                AttachmentUrl = attachmentUrl,
                DeliveryStatus = MessageDeliveryStatus.Delivered,
                SenderType = MessageSenderType.Customer
            };
            _db.Messages.Add(inboundMsg);

            conv.LastMessagePreview = text.Length > 120 ? text[..120] + "..." : text;
            conv.LastMessageAt = DateTimeOffset.UtcNow;
            conv.UnreadCount += 1;
            if (conv.Status == ConversationStatus.Resolved)
                conv.Status = ConversationStatus.Open;

            await _db.SaveChangesAsync(ct);

            var inboundDto = InboxService.ToMessageDto(inboundMsg);
            var convSummary = InboxService.ToListItemDto(conv, new Dictionary<Guid, string>());
            await _realtime.NotifyMessageReceivedAsync(evt.TenantId.Value, inboundDto, convSummary, ct);

            // Trigger AI Agent if AI is enabled on this conversation
            if (conv.HandlingMode == ConversationHandlingMode.AiEnabled)
            {
                try
                {
                    var aiReply = await _ai.GenerateReplyAsync(
                        text,
                        conversationId: conv.Id,
                        customerId: customer.Id,
                        attachmentUrl: msgType == MessageType.Image ? attachmentUrl : null,
                        ct: ct);

                    if (!string.IsNullOrWhiteSpace(aiReply.Reply))
                    {
                        string? outboundMid = null;
                        var deliveryStatus = MessageDeliveryStatus.Sent;
                        string? decryptedPageToken = null;

                        try
                        {
                            var (_, token) = await _integrations.GetChannelWithDecryptedTokenAsync(channel.Id, ct);
                            decryptedPageToken = token;
                            var metaRes = await _meta.SendMessengerTextAsync(token, senderId, aiReply.Reply, ct, aiReply.QuickReplies);
                            outboundMid = metaRes.ExternalMessageId;
                            deliveryStatus = metaRes.Success ? MessageDeliveryStatus.Sent : MessageDeliveryStatus.Failed;
                        }
                        catch (Exception sendEx)
                        {
                            _logger.LogWarning(sendEx, "Failed sending AI reply via Meta API for conversation {ConvId}", conv.Id);
                            deliveryStatus = MessageDeliveryStatus.Failed;
                        }

                        var aiMsg = new Message
                        {
                            TenantId = evt.TenantId.Value,
                            ConversationId = conv.Id,
                            ExternalMessageId = outboundMid,
                            Direction = MessageDirection.Outbound,
                            MessageType = MessageType.Text,
                            Content = aiReply.Reply,
                            DeliveryStatus = deliveryStatus,
                            SenderType = MessageSenderType.Ai
                        };
                        _db.Messages.Add(aiMsg);
                        conv.LastMessagePreview = aiReply.Reply.Length > 120 ? aiReply.Reply[..120] + "..." : aiReply.Reply;
                        conv.LastMessageAt = DateTimeOffset.UtcNow;
                        await _db.SaveChangesAsync(ct);

                        await _realtime.NotifyMessageSentAsync(
                            evt.TenantId.Value,
                            InboxService.ToMessageDto(aiMsg),
                            InboxService.ToListItemDto(conv, new Dictionary<Guid, string>()),
                            ct);

                        // Send official Messenger Order Receipt card when create_order succeeded
                        if (aiReply.OrderReceipt is { } receipt && decryptedPageToken is not null)
                        {
                            try
                            {
                                await _meta.SendMessengerOrderReceiptAsync(
                                    decryptedPageToken,
                                    senderId,
                                    new MetaOrderReceipt(
                                        receipt.OrderNumber,
                                        receipt.CustomerName,
                                        receipt.ProductName,
                                        receipt.ProductImageUrl,
                                        receipt.Quantity,
                                        receipt.UnitPrice,
                                        receipt.SubTotal,
                                        receipt.DeliveryCharge,
                                        receipt.TotalAmount,
                                        receipt.PaymentMethod,
                                        receipt.StreetAddress,
                                        receipt.District),
                                    ct);
                            }
                            catch (Exception rEx)
                            {
                                _logger.LogWarning(rEx, "Failed sending Messenger Order Receipt card for order {OrderNumber}", receipt.OrderNumber);
                            }
                        }

                        // Send matched product cards as a clean Messenger Carousel (Generic Template)
                        if (aiReply.Attachments is { Count: > 0 })
                        {
                            var cards = aiReply.Attachments
                                .Select(a => new MetaCarouselCard(a.Title, a.Subtitle, _meta.ResolvePublicAssetUrl(a.ImageUrl)))
                                .Where(c => !string.IsNullOrWhiteSpace(c.ImageUrl))
                                .ToList();

                            string? carouselMid = null;
                            var carouselStatus = MessageDeliveryStatus.Sent;

                            if (decryptedPageToken is not null && cards.Count > 0)
                            {
                                try
                                {
                                    var cRes = await _meta.SendMessengerCarouselAsync(decryptedPageToken, senderId, cards, ct);
                                    carouselMid = cRes.ExternalMessageId;
                                    carouselStatus = cRes.Success ? MessageDeliveryStatus.Sent : MessageDeliveryStatus.Failed;
                                }
                                catch (Exception cEx)
                                {
                                    _logger.LogWarning(cEx, "Failed sending product carousel to Messenger");
                                    carouselStatus = MessageDeliveryStatus.Failed;
                                }
                            }

                            foreach (var att in aiReply.Attachments)
                            {
                                var imgMsg = new Message
                                {
                                    TenantId = evt.TenantId.Value,
                                    ConversationId = conv.Id,
                                    ExternalMessageId = carouselMid,
                                    Direction = MessageDirection.Outbound,
                                    MessageType = MessageType.Image,
                                    Content = string.IsNullOrWhiteSpace(att.Subtitle) ? att.Title : $"{att.Title} ({att.Subtitle})",
                                    AttachmentUrl = att.ImageUrl,
                                    DeliveryStatus = carouselStatus,
                                    SenderType = MessageSenderType.Ai
                                };
                                _db.Messages.Add(imgMsg);
                                await _db.SaveChangesAsync(ct);

                                await _realtime.NotifyMessageSentAsync(
                                    evt.TenantId.Value,
                                    InboxService.ToMessageDto(imgMsg),
                                    InboxService.ToListItemDto(conv, new Dictionary<Guid, string>()),
                                    ct);
                            }
                        }

                        if (aiReply.EscalatedToHuman)
                        {
                            await _realtime.NotifyAiStatusChangedAsync(evt.TenantId.Value, conv.Id, conv.HandlingMode.ToString(), ct);
                        }
                    }
                }
                catch (Exception aiEx)
                {
                    _logger.LogError(aiEx, "AI Agent failed for conversation {ConvId}; human inbox remains available.", conv.Id);
                }
            }

            _tenantContext.EnableBypass();
            evt.ProcessingStatus = WebhookProcessingStatus.Processed;
            evt.ProcessedAt = DateTimeOffset.UtcNow;
            evt.LastError = null;
            await _db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing WebhookEvent {EventId}", evt.Id);
            _tenantContext.EnableBypass();
            evt.RetryCount += 1;
            evt.LastError = ex.Message;
            evt.ProcessingStatus = evt.RetryCount >= 3 ? WebhookProcessingStatus.DeadLetter : WebhookProcessingStatus.Failed;
            await _db.SaveChangesAsync(ct);
        }
        finally
        {
            _tenantContext.Clear();
        }
    }
}
