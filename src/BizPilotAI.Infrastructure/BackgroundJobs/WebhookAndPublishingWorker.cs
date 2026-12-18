using BizPilotAI.Application.Abstractions;
using BizPilotAI.Application.Modules.Messaging;
using BizPilotAI.Application.Modules.Publishing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace BizPilotAI.Infrastructure.BackgroundJobs;

public sealed class WebhookAndPublishingWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<WebhookAndPublishingWorker> _logger;

    public WebhookAndPublishingWorker(IServiceScopeFactory scopeFactory, ILogger<WebhookAndPublishingWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("BizPilot AI Background Worker started (Webhook processor + Scheduled Post publisher).");

        // Wait briefly for startup migrations
        await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                var webhookProcessor = scope.ServiceProvider.GetRequiredService<WebhookProcessorService>();
                var publishingService = scope.ServiceProvider.GetRequiredService<PublishingService>();

                var webhooksProcessed = await webhookProcessor.ProcessPendingBatchAsync(20, stoppingToken);
                var postsPublished = await publishingService.ProcessDueScheduledPostsAsync(stoppingToken);

                if (webhooksProcessed > 0 || postsPublished > 0)
                {
                    _logger.LogInformation("Worker tick processed {Webhooks} webhook(s) and {Posts} scheduled post(s).", webhooksProcessed, postsPublished);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled error in BizPilot AI Background Worker loop.");
            }

            await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);
        }
    }
}

public sealed class NoOpRealtimeInboxNotifier : IRealtimeInboxNotifier
{
    public Task NotifyMessageReceivedAsync(Guid tenantId, Contracts.Responses.MessageDto message, Contracts.Responses.ConversationListItemDto conversation, CancellationToken ct = default) => Task.CompletedTask;
    public Task NotifyMessageSentAsync(Guid tenantId, Contracts.Responses.MessageDto message, Contracts.Responses.ConversationListItemDto conversation, CancellationToken ct = default) => Task.CompletedTask;
    public Task NotifyConversationUpdatedAsync(Guid tenantId, Contracts.Responses.ConversationListItemDto conversation, CancellationToken ct = default) => Task.CompletedTask;
    public Task NotifyAiStatusChangedAsync(Guid tenantId, Guid conversationId, string handlingMode, CancellationToken ct = default) => Task.CompletedTask;
}
