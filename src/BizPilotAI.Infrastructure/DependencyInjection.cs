using BizPilotAI.Application.Abstractions;
using BizPilotAI.Infrastructure.AI;
using BizPilotAI.Infrastructure.BackgroundJobs;
using BizPilotAI.Infrastructure.Identity;
using BizPilotAI.Infrastructure.Integrations;
using BizPilotAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BizPilotAI.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<SecurityOptions>(configuration.GetSection(SecurityOptions.SectionName));
        services.Configure<AzureOpenAiOptions>(configuration.GetSection(AzureOpenAiOptions.SectionName));
        services.Configure<MetaOptions>(configuration.GetSection(MetaOptions.SectionName));

        services.AddScoped<TenantRlsInterceptor>();

        services.AddDbContext<BizPilotDbContext>((sp, options) =>
        {
            var connString = configuration.GetConnectionString("DefaultConnection")
                             ?? "Host=localhost;Port=5432;Database=bizpilot_ai;Username=postgres;Password=postgres";
            options
                .UseNpgsql(connString, npgsql =>
                {
                    npgsql.MigrationsAssembly(typeof(BizPilotDbContext).Assembly.FullName);
                    npgsql.EnableRetryOnFailure(3);
                })
                .UseSnakeCaseNamingConvention()
                .AddInterceptors(sp.GetRequiredService<TenantRlsInterceptor>());
        });

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<BizPilotDbContext>());

        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddSingleton<ISecretProtector, AesGcmSecretProtector>();
        services.AddScoped<IRealtimeInboxNotifier, NoOpRealtimeInboxNotifier>();

        services.AddHttpClient<IAiProvider, AzureOpenAiProvider>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(45);
        });

        services.AddHttpClient<IMetaGraphClient, MetaGraphClient>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(20);
        });

        return services;
    }
}
