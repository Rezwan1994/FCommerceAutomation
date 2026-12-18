using BizPilotAI.Application.Modules.Marketing;
using BizPilotAI.Application.Modules.Publishing;
using BizPilotAI.Contracts.Requests;
using BizPilotAI.Contracts.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BizPilotAI.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/marketing")]
public sealed class MarketingController : ControllerBase
{
    private readonly MarketingService _marketing;
    private readonly PublishingService _publishing;

    public MarketingController(MarketingService marketing, PublishingService publishing)
    {
        _marketing = marketing;
        _publishing = publishing;
    }

    [HttpGet("brand-profile")]
    public async Task<ActionResult<BrandProfileDto>> GetBrandProfile(CancellationToken ct)
        => Ok(await _marketing.GetBrandProfileAsync(ct));

    [HttpPut("brand-profile")]
    public async Task<ActionResult<BrandProfileDto>> UpsertBrandProfile([FromBody] UpsertBrandProfileRequest request, CancellationToken ct)
        => Ok(await _marketing.UpsertBrandProfileAsync(request, ct));

    [HttpPost("generate")]
    public async Task<ActionResult<GeneratedMarketingContentDto>> Generate([FromBody] GenerateMarketingContentRequest request, CancellationToken ct)
        => Ok(await _marketing.GenerateContentAsync(request, ct));

    [HttpGet("posts")]
    public async Task<ActionResult<List<ContentPostDto>>> GetPosts([FromQuery] string? status, CancellationToken ct)
        => Ok(await _marketing.GetPostsAsync(status, ct));

    [HttpPost("posts")]
    public async Task<ActionResult<ContentPostDto>> CreatePost([FromBody] CreateContentPostRequest request, CancellationToken ct)
        => Ok(await _marketing.CreatePostAsync(request, ct));

    [HttpPut("posts/{id:guid}")]
    public async Task<ActionResult<ContentPostDto>> UpdatePost(Guid id, [FromBody] UpdateContentPostRequest request, CancellationToken ct)
        => Ok(await _marketing.UpdatePostAsync(id, request, ct));

    [HttpPost("posts/{id:guid}/submit-approval")]
    public async Task<ActionResult<ContentPostDto>> SubmitForApproval(Guid id, CancellationToken ct)
        => Ok(await _marketing.SubmitForApprovalAsync(id, ct));

    [HttpPost("posts/{id:guid}/approve")]
    public async Task<ActionResult<ContentPostDto>> ApprovePost(Guid id, [FromBody] ApproveContentRequest request, CancellationToken ct)
        => Ok(await _marketing.ApprovePostAsync(id, request, ct));

    [HttpPost("posts/{id:guid}/schedule")]
    public async Task<ActionResult<ContentPostDto>> SchedulePost(Guid id, [FromBody] ScheduleContentPostRequest request, CancellationToken ct)
        => Ok(await _publishing.SchedulePostAsync(id, request, ct));

    [HttpPost("posts/{id:guid}/cancel")]
    public async Task<ActionResult<ContentPostDto>> CancelScheduledPost(Guid id, CancellationToken ct)
        => Ok(await _publishing.CancelScheduledPostAsync(id, ct));

    [HttpPost("posts/{id:guid}/retry")]
    public async Task<ActionResult<ContentPostDto>> RetryFailedPost(Guid id, CancellationToken ct)
        => Ok(await _publishing.RetryFailedPostAsync(id, ct));
}
