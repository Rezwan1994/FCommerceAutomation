using BizPilotAI.Application;
using BizPilotAI.Infrastructure;
using BizPilotAI.Infrastructure.BackgroundJobs;
using Serilog;

var builder = Host.CreateApplicationBuilder(args);

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateLogger();

builder.Services.AddSerilog();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHostedService<WebhookAndPublishingWorker>();

var host = builder.Build();
await host.RunAsync();
