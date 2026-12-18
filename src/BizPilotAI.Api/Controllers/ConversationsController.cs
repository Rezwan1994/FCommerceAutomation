using BizPilotAI.Application.Modules.Inbox;
using BizPilotAI.Contracts.Requests;
using BizPilotAI.Contracts.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BizPilotAI.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/conversations")]
public sealed class ConversationsController : ControllerBase
{
    private readonly InboxService _inbox;

    public ConversationsController(InboxService inbox)
    {
        _inbox = inbox;
    }

    [HttpGet]
    public async Task<ActionResult<List<ConversationListItemDto>>> GetConversations(
        [FromQuery] string? search,
        [FromQuery] string? status,
        [FromQuery] string? filter,
        CancellationToken ct)
        => Ok(await _inbox.GetConversationsAsync(search, status, filter, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ConversationDetailDto>> GetById(Guid id, CancellationToken ct)
        => Ok(await _inbox.GetConversationDetailAsync(id, ct));

    [HttpGet("{id:guid}/messages")]
    public async Task<ActionResult<List<MessageDto>>> GetMessages(Guid id, CancellationToken ct)
        => Ok(await _inbox.GetMessagesAsync(id, ct));

    [HttpPost("{id:guid}/messages")]
    public async Task<ActionResult<MessageDto>> SendMessage(Guid id, [FromBody] SendMessageRequest request, CancellationToken ct)
        => Ok(await _inbox.SendAgentMessageAsync(id, request, ct));

    [HttpPost("{id:guid}/assign")]
    public async Task<ActionResult<ConversationListItemDto>> Assign(Guid id, [FromBody] AssignConversationRequest request, CancellationToken ct)
        => Ok(await _inbox.AssignConversationAsync(id, request, ct));

    [HttpPut("{id:guid}/status")]
    public async Task<ActionResult<ConversationListItemDto>> UpdateStatus(Guid id, [FromBody] UpdateConversationStatusRequest request, CancellationToken ct)
        => Ok(await _inbox.UpdateStatusAsync(id, request, ct));

    [HttpPost("{id:guid}/notes")]
    public async Task<ActionResult<ConversationNoteDto>> AddNote(Guid id, [FromBody] AddConversationNoteRequest request, CancellationToken ct)
        => Ok(await _inbox.AddNoteAsync(id, request, ct));

    [HttpPost("{id:guid}/pause-ai")]
    public async Task<ActionResult<ConversationListItemDto>> PauseAi(Guid id, CancellationToken ct)
        => Ok(await _inbox.PauseAiAsync(id, ct));

    [HttpPost("{id:guid}/resume-ai")]
    public async Task<ActionResult<ConversationListItemDto>> ResumeAi(Guid id, CancellationToken ct)
        => Ok(await _inbox.ResumeAiAsync(id, ct));

    [HttpPost("{id:guid}/ai-suggest")]
    public async Task<ActionResult<AiTestResponse>> GetAiSuggestion(Guid id, CancellationToken ct)
        => Ok(await _inbox.GetAiSuggestionAsync(id, ct));
}
