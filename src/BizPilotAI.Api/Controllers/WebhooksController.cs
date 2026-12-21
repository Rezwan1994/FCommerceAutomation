using System.Text;
using BizPilotAI.Application.Abstractions;
using BizPilotAI.Application.Modules.Messaging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BizPilotAI.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/v1/webhooks/meta")]
public sealed class WebhooksController : ControllerBase
{
    private readonly IMetaGraphClient _meta;
    private readonly WebhookIngestionService _ingestion;
    private readonly ILogger<WebhooksController> _logger;

    public WebhooksController(IMetaGraphClient meta, WebhookIngestionService ingestion, ILogger<WebhooksController> logger)
    {
        _meta = meta;
        _ingestion = ingestion;
        _logger = logger;
    }

    /// <summary>
    /// Meta Webhook Verification Challenge endpoint.
    /// </summary>
    [HttpGet("messenger")]
    public IActionResult VerifyMessengerWebhook(
        [FromQuery(Name = "hub.mode")] string? mode,
        [FromQuery(Name = "hub.verify_token")] string? verifyToken,
        [FromQuery(Name = "hub.challenge")] string? challenge)
    {
        if (string.Equals(mode, "subscribe", StringComparison.OrdinalIgnoreCase) &&
            _meta.ValidateVerifyToken(verifyToken))
        {
            return Content(challenge ?? "", "text/plain");
        }

        return Forbid();
    }

    /// <summary>
    /// Receives incoming Meta Messenger webhooks, validates X-Hub-Signature-256 against raw body,
    /// stores event idempotently in PostgreSQL, and returns HTTP 200 fast without blocking on LLM calls.
    /// </summary>
    [HttpPost("messenger")]
    [RequestSizeLimit(1_048_576)] // 1 MB limit
    public async Task<IActionResult> ReceiveMessengerWebhook(CancellationToken ct)
    {
        using var reader = new StreamReader(Request.Body, Encoding.UTF8);
        var rawPayload = await reader.ReadToEndAsync(ct);

        var signature = Request.Headers["X-Hub-Signature-256"].FirstOrDefault();
        var correlationId = HttpContext.TraceIdentifier;

        _logger.LogInformation("Incoming Meta webhook POST. HasSignature={HasSig}, Bytes={Len}, CorrelationId={CorrelationId}",
            !string.IsNullOrWhiteSpace(signature), rawPayload.Length, correlationId);

        var (accepted, stored, error) = await _ingestion.IngestMetaWebhookAsync(rawPayload, signature, correlationId, ct);
        if (!accepted)
        {
            return Unauthorized(new { error });
        }

        return Ok(new { received = true, storedEvents = stored, correlationId });
    }

    /// <summary>
    /// Meta User Data Deletion Callback URL (required for Meta App Review).
    /// Verifies signed_request and returns confirmation_code + status URL.
    /// </summary>
    [HttpPost("data-deletion")]
    public IActionResult HandleDataDeletion([FromForm(Name = "signed_request")] string? signedRequest)
    {
        if (string.IsNullOrWhiteSpace(signedRequest) || !_meta.TryParseSignedRequest(signedRequest, out var metaUserId))
        {
            return BadRequest(new { error = "Invalid signed_request." });
        }

        var confirmationCode = $"qai_del_{Guid.NewGuid():N}"[..20];
        var baseUrl = $"{Request.Scheme}://{Request.Host}";
        var statusUrl = $"{baseUrl}/data-deletion?code={Uri.EscapeDataString(confirmationCode)}";

        _logger.LogInformation("Meta data deletion request processed. MetaUserId={MetaUserId}, ConfirmationCode={Code}",
            metaUserId ?? "unknown", confirmationCode);

        return Ok(new
        {
            url = statusUrl,
            confirmation_code = confirmationCode
        });
    }
}
