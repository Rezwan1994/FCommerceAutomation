using BizPilotAI.Application.Abstractions;
using BizPilotAI.Application.Modules.Integrations;
using BizPilotAI.Application.Modules.Messaging;
using BizPilotAI.Contracts.Requests;
using BizPilotAI.Contracts.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BizPilotAI.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/integrations")]
public sealed class IntegrationsController : ControllerBase
{
    private readonly IntegrationService _integrations;
    private readonly WebhookIngestionService _webhookIngestion;
    private readonly WebhookProcessorService _webhookProcessor;
    private readonly IMetaGraphClient _meta;
    private readonly ITenantContext _tenantContext;

    public IntegrationsController(
        IntegrationService integrations,
        WebhookIngestionService webhookIngestion,
        WebhookProcessorService webhookProcessor,
        IMetaGraphClient meta,
        ITenantContext tenantContext)
    {
        _integrations = integrations;
        _webhookIngestion = webhookIngestion;
        _webhookProcessor = webhookProcessor;
        _meta = meta;
        _tenantContext = tenantContext;
    }

    [HttpGet("meta/connect")]
    public ActionResult<MetaConnectUrlResponse> GetMetaConnectUrl()
        => Ok(_integrations.GetMetaOAuthUrl());

    [HttpGet("meta/callback")]
    [AllowAnonymous]
    public async Task<ActionResult<object>> MetaCallback([FromQuery] string code, [FromQuery] string state, CancellationToken ct)
    {
        var pages = await _meta.ExchangeCodeAndGetPagesAsync(code, ct);
        return Ok(new { state, pagesCount = pages.Count, pages = pages.Select(p => new { p.PageId, p.Name }) });
    }

    [HttpGet("channels")]
    public async Task<ActionResult<List<ConnectedChannelDto>>> GetChannels(CancellationToken ct)
        => Ok(await _integrations.GetChannelsAsync(ct));

    [HttpPost("channels/meta")]
    public async Task<ActionResult<ConnectedChannelDto>> ConnectMetaPage([FromBody] ConnectMetaPageRequest request, CancellationToken ct)
        => Ok(await _integrations.ConnectPageAsync(request, ct));

    [HttpDelete("channels/{id:guid}")]
    public async Task<IActionResult> Disconnect(Guid id, CancellationToken ct)
    {
        await _integrations.DisconnectChannelAsync(id, ct);
        return NoContent();
    }

    [HttpPost("channels/{id:guid}/reconnect")]
    public async Task<ActionResult<ConnectedChannelDto>> Reconnect(Guid id, [FromBody] ConnectMetaPageRequest request, CancellationToken ct)
        => Ok(await _integrations.ReconnectChannelAsync(id, request.AccessToken, ct));

    /// <summary>
    /// Simulates an incoming Facebook Messenger webhook event for local end-to-end testing
    /// of the Webhook -> AI Agent (gpt-5-mini) -> Live Inventory -> SignalR Inbox flow.
    /// </summary>
    [HttpPost("meta/simulate-message")]
    public async Task<ActionResult<object>> SimulateIncomingMessage([FromBody] SimulateWebhookMessageRequest request, CancellationToken ct)
    {
        var eventId = await _webhookIngestion.EnqueueSimulatedMessageEventAsync(
            _tenantContext.TenantId,
            request.ConnectedChannelId,
            request.SenderExternalId,
            request.SenderName,
            request.MessageText,
            request.ExternalMessageId,
            ct);

        await _webhookProcessor.ProcessEventByIdAsync(eventId, ct);
        return Ok(new { accepted = true, webhookEventId = eventId });
    }
}
