using System.Text;
using BizPilotAI.Api.Hubs;
using BizPilotAI.Api.Middleware;
using BizPilotAI.Application;
using BizPilotAI.Application.Abstractions;
using BizPilotAI.Infrastructure;
using BizPilotAI.Infrastructure.BackgroundJobs;
using BizPilotAI.Infrastructure.Identity;
using BizPilotAI.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, cfg) =>
    cfg.ReadFrom.Configuration(ctx.Configuration)
       .WriteTo.Console());

var useInMemory = builder.Configuration.GetValue<bool>("Database:UseInMemory");

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddScoped<IRealtimeInboxNotifier, SignalRRealtimeInboxNotifier>();

if (builder.Configuration.GetValue("BackgroundWorkers:Enabled", true) && !useInMemory)
{
    builder.Services.AddHostedService<WebhookAndPublishingWorker>();
}

var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidAudience = jwtOptions.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SecretKey)),
            ClockSkew = TimeSpan.FromMinutes(1)
        };

        // Allow SignalR WebSocket handshake token via query string for /hubs/inbox
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddMemoryCache();
builder.Services.AddControllers();
builder.Services.AddSignalR();
builder.Services.AddOpenApi();

var frontendUrl = builder.Configuration.GetValue<string>("App:FrontendUrl") ?? "http://localhost:4200";
builder.Services.AddCors(options =>
{
    options.AddPolicy("BizPilotFrontend", policy =>
    {
        policy.WithOrigins(frontendUrl, "http://localhost:4200", "http://127.0.0.1:4200")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

var app = builder.Build();

// Initialize DB & Seed
await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<BizPilotDbContext>();
    var tenantContext = scope.ServiceProvider.GetRequiredService<IMutableTenantContext>();
    var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
    var secretProtector = scope.ServiceProvider.GetRequiredService<ISecretProtector>();

    if (db.Database.IsRelational())
    {
        await db.Database.MigrateAsync();
    }
    else
    {
        await db.Database.EnsureCreatedAsync();
    }

    var seedDemo = app.Configuration.GetValue("Database:SeedDemoTenant", true);
    await DatabaseSeeder.SeedAsync(db, tenantContext, passwordHasher, secretProtector, seedDemo);
}

app.UseMiddleware<ExceptionHandlingMiddleware>();

var webRoot = app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot");
Directory.CreateDirectory(webRoot);
app.UseStaticFiles();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseCors("BizPilotFrontend");
app.UseAuthentication();
app.UseMiddleware<TenantResolutionMiddleware>();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy",
    service = "BizPilotAI.Api",
    timestamp = DateTimeOffset.UtcNow
}));

app.MapControllers();
app.MapHub<InboxHub>("/hubs/inbox");

app.Run();

public partial class Program;
