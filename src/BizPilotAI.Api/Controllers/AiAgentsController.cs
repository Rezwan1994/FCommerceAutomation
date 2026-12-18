using BizPilotAI.Application.Modules.AI;
using BizPilotAI.Application.Modules.Knowledge;
using BizPilotAI.Contracts.Requests;
using BizPilotAI.Contracts.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BizPilotAI.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/ai")]
public sealed class AiAgentsController : ControllerBase
{
    private readonly AiAgentOrchestrator _orchestrator;
    private readonly KnowledgeService _knowledge;

    public AiAgentsController(AiAgentOrchestrator orchestrator, KnowledgeService knowledge)
    {
        _orchestrator = orchestrator;
        _knowledge = knowledge;
    }

    [HttpGet("agents")]
    public async Task<ActionResult<List<AiAgentDto>>> GetAgents(CancellationToken ct)
        => Ok(await _orchestrator.GetAgentsAsync(ct));

    [HttpPost("agents")]
    public async Task<ActionResult<AiAgentDto>> CreateAgent([FromBody] UpsertAiAgentRequest request, CancellationToken ct)
        => Ok(await _orchestrator.CreateAgentAsync(request, ct));

    [HttpPut("agents/{id:guid}")]
    public async Task<ActionResult<AiAgentDto>> UpdateAgent(Guid id, [FromBody] UpsertAiAgentRequest request, CancellationToken ct)
        => Ok(await _orchestrator.UpdateAgentAsync(id, request, ct));

    [HttpPost("agents/{id:guid}/test")]
    public async Task<ActionResult<AiTestResponse>> TestAgent(Guid id, [FromBody] TestAiAgentRequest request, CancellationToken ct)
        => Ok(await _orchestrator.GenerateReplyAsync(request.Message, agentId: id, conversationId: request.ConversationId, ct: ct));

    [HttpGet("knowledge")]
    public async Task<ActionResult<List<KnowledgeSourceDto>>> GetKnowledgeSources(CancellationToken ct)
        => Ok(await _knowledge.GetSourcesAsync(ct));

    [HttpPost("agents/{id:guid}/knowledge")]
    [HttpPost("knowledge")]
    public async Task<ActionResult<KnowledgeSourceDto>> CreateKnowledgeSource([FromBody] CreateKnowledgeSourceRequest request, CancellationToken ct)
        => Ok(await _knowledge.IngestSourceAsync(request, ct));

    [HttpDelete("knowledge/{id:guid}")]
    public async Task<IActionResult> DeleteKnowledgeSource(Guid id, CancellationToken ct)
    {
        await _knowledge.DeleteSourceAsync(id, ct);
        return NoContent();
    }
}
