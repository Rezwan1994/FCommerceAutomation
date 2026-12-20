using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BizPilotAI.Application.Abstractions;
using BizPilotAI.Domain.Entities;
using BizPilotAI.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BizPilotAI.Application.Modules.Messaging;

/// <summary>
/// Durably ingests incoming Meta Messenger webhook events with signature validation and idempotency
/// before returning HTTP 200. Background workers process pending events asynchronously.
/// </summary>
public sealed class WebhookIngestionService
{
    private readonly IApplicationDbContext _db;
    private readonly IMutableTenantContext _tenantContext;
    private readonly IMetaGraphClient _meta;
    private readonly ILogger<WebhookIngestionService> _logger;

    public WebhookIngestionService(
        IApplicationDbContext db,
        IMutableTenantContext tenantContext,
        IMetaGraphClient meta,
        ILogger<WebhookIngestionService> logger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _meta = meta;
        _logger = logger;
    }

    public async Task<(bool Accepted, int EventsStored, string? Error)> IngestMetaWebhookAsync(
        string rawPayload,
        string? signatureHeader,
        string correlationId,
        CancellationToken ct = default)
    {
        if (!_meta.ValidateWebhookSignature(rawPayload, signatureHeader))
        {
            _logger.LogWarning("Rejected Meta webhook with invalid signature. CorrelationId={CorrelationId}", correlationId);
            return (false, 0, "Invalid webhook signature.");
        }

        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(rawPayload);
        }
        catch (JsonException)
        {
            return (false, 0, "Malformed JSON payload.");
        }

        using (doc)
        {
            _tenantContext.EnableBypass();
            var stored = 0;

            if (!doc.RootElement.TryGetProperty("entry", out var entries) || entries.ValueKind != JsonValueKind.Array)
            {
                // Store raw event with hash key
                var key = ComputeHashKey(rawPayload);
                stored += await TryStoreEventAsync(null, null, key, "meta.unknown", rawPayload, correlationId, ct);
                return (true, stored, null);
            }

            foreach (var entry in entries.EnumerateArray())
            {
                var pageId = entry.TryGetProperty("id", out var idProp) ? idProp.GetString() : null;
                ConnectedChannel? channel = null;
                if (!string.IsNullOrWhiteSpace(pageId))
                {
                    channel = await _db.ConnectedChannels
                        .FirstOrDefaultAsync(c => c.ExternalAccountId == pageId && c.ChannelType == ChannelType.FacebookMessenger, ct);
                }

                if (entry.TryGetProperty("messaging", out var messagingArr) && messagingArr.ValueKind == JsonValueKind.Array)
                {
                    foreach (var msgEvent in messagingArr.EnumerateArray())
                    {
                        var eventPayload = msgEvent.GetRawText();
                        var eventKey = ExtractMessengerEventKey(pageId, msgEvent, eventPayload);
                        var eventType = msgEvent.TryGetProperty("message", out _) ? "messenger.message"
                            : msgEvent.TryGetProperty("postback", out _) ? "messenger.postback"
                            : msgEvent.TryGetProperty("delivery", out _) ? "messenger.delivery"
                            : msgEvent.TryGetProperty("read", out _) ? "messenger.read"
                            : "messenger.event";

                        stored += await TryStoreEventAsync(channel?.TenantId, channel?.Id, eventKey, eventType, eventPayload, correlationId, ct);
                    }
                }
            }

            return (true, stored, null);
        }
    }

    public async Task<Guid> EnqueueSimulatedMessageEventAsync(
        Guid tenantId,
        Guid connectedChannelId,
        string senderExternalId,
        string senderName,
        string text,
        string? externalMessageId,
        CancellationToken ct = default)
    {
        var mid = string.IsNullOrWhiteSpace(externalMessageId) ? $"sim_{Guid.NewGuid():N}" : externalMessageId.Trim();
        var payload = JsonSerializer.Serialize(new
        {
            sender = new { id = senderExternalId, name = senderName },
            timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            message = new { mid, text }
        });

        var evt = new WebhookEvent
        {
            TenantId = tenantId,
            ConnectedChannelId = connectedChannelId,
            Provider = "meta",
            EventKey = $"sim:{connectedChannelId}:{mid}",
            EventType = "messenger.message",
            PayloadJson = payload,
            ProcessingStatus = WebhookProcessingStatus.Pending,
            CorrelationId = Guid.NewGuid().ToString("N")
        };

        _db.WebhookEvents.Add(evt);
        await _db.SaveChangesAsync(ct);
        return evt.Id;
    }

    private async Task<int> TryStoreEventAsync(
        Guid? tenantId,
        Guid? connectedChannelId,
        string eventKey,
        string eventType,
        string payloadJson,
        string correlationId,
        CancellationToken ct)
    {
        var exists = await _db.WebhookEvents.AnyAsync(e => e.Provider == "meta" && e.EventKey == eventKey, ct);
        if (exists)
        {
            _logger.LogInformation("Duplicate Meta webhook ignored safely. EventKey={EventKey}", eventKey);
            return 0;
        }

        _db.WebhookEvents.Add(new WebhookEvent
        {
            TenantId = tenantId,
            ConnectedChannelId = connectedChannelId,
            Provider = "meta",
            EventKey = eventKey,
            EventType = eventType,
            PayloadJson = payloadJson,
            ProcessingStatus = WebhookProcessingStatus.Pending,
            CorrelationId = correlationId
        });

        try
        {
            await _db.SaveChangesAsync(ct);
            return 1;
        }
        catch (DbUpdateException)
        {
            // Concurrent duplicate prevented by unique constraint (Provider, EventKey)
            return 0;
        }
    }

    private static string ExtractMessengerEventKey(string? pageId, JsonElement msgEvent, string rawText)
    {
        if (msgEvent.TryGetProperty("message", out var msg) && msg.TryGetProperty("mid", out var mid))
        {
            var midVal = mid.GetString();
            if (!string.IsNullOrWhiteSpace(midVal))
                return $"mid:{midVal}";
        }
        return $"hash:{pageId}:{ComputeHashKey(rawText)}";
    }

    private static string ComputeHashKey(string content) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(content)))[..32].ToLowerInvariant();
}
