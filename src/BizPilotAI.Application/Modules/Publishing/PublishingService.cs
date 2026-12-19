using System.Text.Json;
using BizPilotAI.Application.Abstractions;
using BizPilotAI.Application.Modules.Billing;
using BizPilotAI.Application.Modules.Integrations;
using BizPilotAI.Application.Modules.Marketing;
using BizPilotAI.Contracts.Requests;
using BizPilotAI.Contracts.Responses;
using BizPilotAI.Domain.Constants;
using BizPilotAI.Domain.Entities;
using BizPilotAI.Domain.Enums;
using BizPilotAI.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BizPilotAI.Application.Modules.Publishing;

public sealed class PublishingService
{
    private readonly IApplicationDbContext _db;
    private readonly IMutableTenantContext _tenantContext;
    private readonly IntegrationService _integrations;
    private readonly IMetaGraphClient _meta;
    private readonly SubscriptionGuard _subscriptionGuard;
    private readonly ILogger<PublishingService> _logger;

    public PublishingService(
        IApplicationDbContext db,
        IMutableTenantContext tenantContext,
        IntegrationService integrations,
        IMetaGraphClient meta,
        SubscriptionGuard subscriptionGuard,
        ILogger<PublishingService> logger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _integrations = integrations;
        _meta = meta;
        _subscriptionGuard = subscriptionGuard;
        _logger = logger;
    }

    public async Task<ContentPostDto> SchedulePostAsync(Guid postId, ScheduleContentPostRequest request, CancellationToken ct = default)
    {
        if (!_tenantContext.HasPermission(Permissions.MarketingPublish))
            throw new ForbiddenException();

        await _subscriptionGuard.EnsureActiveSubscriptionAsync(requireContentScheduling: true, ct: ct);

        var post = await _db.ContentPosts.Include(p => p.ScheduledPosts).FirstOrDefaultAsync(p => p.Id == postId, ct)
            ?? throw new NotFoundException(nameof(ContentPost), postId);

        if (post.Status != ContentStatus.Approved && post.Status != ContentStatus.Failed)
            throw new ValidationException("Only approved posts can be scheduled for publishing.");

        var channel = await _db.ConnectedChannels.FirstOrDefaultAsync(c => c.Id == request.ConnectedChannelId, ct)
            ?? throw new NotFoundException(nameof(ConnectedChannel), request.ConnectedChannelId);

        if (channel.ConnectionStatus != ConnectionStatus.Connected)
            throw new ValidationException("Selected Facebook Page is currently disconnected.");

        var sched = new ScheduledPost
        {
            TenantId = _tenantContext.TenantId,
            ContentPostId = post.Id,
            ConnectedChannelId = channel.Id,
            ScheduledAt = request.ScheduledAt,
            Status = ContentStatus.Scheduled
        };
        _db.ScheduledPosts.Add(sched);
        post.Status = ContentStatus.Scheduled;

        await _db.SaveChangesAsync(ct);

        // If scheduled for now or earlier, execute immediately
        if (request.ScheduledAt <= DateTimeOffset.UtcNow.AddSeconds(5))
        {
            await ExecuteScheduledPostAsync(sched, post, ct);
        }

        return MarketingService.ToPostDto(post);
    }

    public async Task<ContentPostDto> CancelScheduledPostAsync(Guid postId, CancellationToken ct = default)
    {
        if (!_tenantContext.HasPermission(Permissions.MarketingPublish))
            throw new ForbiddenException();

        var post = await _db.ContentPosts.Include(p => p.ScheduledPosts).FirstOrDefaultAsync(p => p.Id == postId, ct)
            ?? throw new NotFoundException(nameof(ContentPost), postId);

        foreach (var sched in post.ScheduledPosts.Where(s => s.Status == ContentStatus.Scheduled))
        {
            sched.Status = ContentStatus.Cancelled;
        }
        post.Status = ContentStatus.Cancelled;
        await _db.SaveChangesAsync(ct);

        return MarketingService.ToPostDto(post);
    }

    public async Task<ContentPostDto> RetryFailedPostAsync(Guid postId, CancellationToken ct = default)
    {
        if (!_tenantContext.HasPermission(Permissions.MarketingPublish))
            throw new ForbiddenException();

        var post = await _db.ContentPosts.Include(p => p.ScheduledPosts).FirstOrDefaultAsync(p => p.Id == postId, ct)
            ?? throw new NotFoundException(nameof(ContentPost), postId);

        var sched = post.ScheduledPosts.OrderByDescending(s => s.CreatedAt).FirstOrDefault()
            ?? throw new ValidationException("No scheduled job exists for this post.");

        sched.Status = ContentStatus.Scheduled;
        sched.ScheduledAt = DateTimeOffset.UtcNow;
        sched.LastError = null;
        post.Status = ContentStatus.Scheduled;
        await _db.SaveChangesAsync(ct);

        await ExecuteScheduledPostAsync(sched, post, ct);
        return MarketingService.ToPostDto(post);
    }

    public async Task<int> ProcessDueScheduledPostsAsync(CancellationToken ct = default)
    {
        _tenantContext.EnableBypass();
        var now = DateTimeOffset.UtcNow;
        var dueJobs = await _db.ScheduledPosts
            .Include(s => s.ContentPost)
            .Where(s => s.Status == ContentStatus.Scheduled && s.ScheduledAt <= now)
            .OrderBy(s => s.ScheduledAt)
            .Take(20)
            .ToListAsync(ct);

        foreach (var job in dueJobs)
        {
            _tenantContext.SetSystemTenantScope(job.TenantId);
            await ExecuteScheduledPostAsync(job, job.ContentPost, ct);
        }

        _tenantContext.Clear();
        return dueJobs.Count;
    }

    private async Task ExecuteScheduledPostAsync(ScheduledPost job, ContentPost post, CancellationToken ct)
    {
        try
        {
            job.Status = ContentStatus.Publishing;
            post.Status = ContentStatus.Publishing;
            await _db.SaveChangesAsync(ct);

            var (channel, pageToken) = await _integrations.GetChannelWithDecryptedTokenAsync(job.ConnectedChannelId, ct);

            List<string> tags;
            try { tags = JsonSerializer.Deserialize<List<string>>(post.HashtagsJson) ?? []; }
            catch { tags = []; }

            var fullText = string.Join("\n\n", new[]
            {
                post.Headline,
                post.Caption,
                post.CallToAction,
                tags.Count > 0 ? string.Join(" ", tags) : null
            }.Where(s => !string.IsNullOrWhiteSpace(s)));

            var result = await _meta.PublishPagePostAsync(channel.ExternalAccountId, pageToken, fullText, post.CreativeUrl, ct);
            if (result.Success && !string.IsNullOrWhiteSpace(result.ExternalPostId))
            {
                job.Status = ContentStatus.Published;
                job.ExternalPostId = result.ExternalPostId;
                job.PublishedAt = DateTimeOffset.UtcNow;
                job.LastError = null;
                post.Status = ContentStatus.Published;
            }
            else
            {
                job.RetryCount += 1;
                job.Status = ContentStatus.Failed;
                job.LastError = result.ErrorMessage ?? "External API did not confirm publication.";
                post.Status = ContentStatus.Failed;
            }
            await _db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Publishing job failed for ScheduledPost {Id}", job.Id);
            job.RetryCount += 1;
            job.Status = ContentStatus.Failed;
            job.LastError = ex.Message;
            post.Status = ContentStatus.Failed;
            await _db.SaveChangesAsync(ct);
        }
    }
}
