using BizPilotAI.Application.Abstractions;
using BizPilotAI.Application.Common;
using BizPilotAI.Application.Modules.AI;
using BizPilotAI.Application.Modules.Analytics;
using BizPilotAI.Application.Modules.Billing;
using BizPilotAI.Application.Modules.Catalog;
using BizPilotAI.Application.Modules.CRM;
using BizPilotAI.Application.Modules.Identity;
using BizPilotAI.Application.Modules.Inbox;
using BizPilotAI.Application.Modules.Integrations;
using BizPilotAI.Application.Modules.Knowledge;
using BizPilotAI.Application.Modules.Marketing;
using BizPilotAI.Application.Modules.Messaging;
using BizPilotAI.Application.Modules.Orders;
using BizPilotAI.Application.Modules.Publishing;
using BizPilotAI.Application.Modules.Tenancy;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace BizPilotAI.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<TenantContext>();
        services.AddScoped<ITenantContext>(sp => sp.GetRequiredService<TenantContext>());
        services.AddScoped<IMutableTenantContext>(sp => sp.GetRequiredService<TenantContext>());

        services.AddScoped<AuthService>();
        services.AddScoped<WorkspaceService>();
        services.AddScoped<IntegrationService>();
        services.AddScoped<WebhookIngestionService>();
        services.AddScoped<WebhookProcessorService>();
        services.AddScoped<InboxService>();
        services.AddScoped<AiAgentOrchestrator>();
        services.AddScoped<KnowledgeService>();
        services.AddScoped<CatalogService>();
        services.AddScoped<LeadService>();
        services.AddScoped<OrderService>();
        services.AddScoped<MarketingService>();
        services.AddScoped<PublishingService>();
        services.AddScoped<AnalyticsService>();
        services.AddScoped<SubscriptionGuard>();
        services.AddScoped<PlatformAdminService>();

        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        return services;
    }
}
