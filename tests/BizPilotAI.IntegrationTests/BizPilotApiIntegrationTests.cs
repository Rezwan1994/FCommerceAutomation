using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using BizPilotAI.Contracts.Requests;
using BizPilotAI.Contracts.Responses;
using BizPilotAI.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BizPilotAI.IntegrationTests;

public sealed class BizPilotWebAppFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = $"BizPilotIntTest_{Guid.NewGuid():N}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, cfg) =>
        {
            cfg.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Database:UseInMemory"] = "true",
                ["Database:SeedDemoTenant"] = "true",
                ["BackgroundWorkers:Enabled"] = "false",
                ["AzureOpenAI:UseMockWhenUnconfigured"] = "true"
            });
        });

        builder.ConfigureServices(services =>
        {
            var descriptors = services.Where(d =>
                d.ServiceType == typeof(DbContextOptions<BizPilotDbContext>) ||
                d.ServiceType == typeof(DbContextOptions) ||
                d.ServiceType.FullName?.Contains("IDbContextOptionsConfiguration") == true).ToList();
            foreach (var d in descriptors) services.Remove(d);

            services.AddDbContext<BizPilotDbContext>(opt => opt.UseInMemoryDatabase(_dbName));
        });
    }
}

public sealed class BizPilotApiIntegrationTests : IClassFixture<BizPilotWebAppFactory>
{
    private readonly HttpClient _client;

    public BizPilotApiIntegrationTests(BizPilotWebAppFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task HealthEndpoint_ReturnsHealthy()
    {
        var res = await _client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    [Fact]
    public async Task EndToEnd_MultiTenantIsolation_And_AiSalesFlow()
    {
        // 1. Register Tenant A
        var regA = await _client.PostAsJsonAsync("/api/v1/auth/register",
            new RegisterRequest("Tenant A Owner", $"a_{Guid.NewGuid():N}@shop.bd", "Pass@1234", "Chattogram Wear"));
        Assert.Equal(HttpStatusCode.OK, regA.StatusCode);
        var authA = (await regA.Content.ReadFromJsonAsync<AuthResponse>())!;

        // 2. Register Tenant B
        var regB = await _client.PostAsJsonAsync("/api/v1/auth/register",
            new RegisterRequest("Tenant B Owner", $"b_{Guid.NewGuid():N}@shop.bd", "Pass@1234", "Sylhet Crafts"));
        Assert.Equal(HttpStatusCode.OK, regB.StatusCode);
        var authB = (await regB.Content.ReadFromJsonAsync<AuthResponse>())!;

        // 3. Create Product under Tenant A
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authA.AccessToken);
        var createProd = await _client.PostAsJsonAsync("/api/v1/products", new UpsertProductRequest(
            "Black Casual Shirt", "Slim fit cotton shirt", "CTG-BLK-01", 1250m, null, null, null, true,
            [new CreateProductVariantRequest("CTG-BLK-01-L", "L", "Black", null, 15, 3)]));
        Assert.Equal(HttpStatusCode.OK, createProd.StatusCode);
        var prodA = (await createProd.Content.ReadFromJsonAsync<ProductDto>())!;

        // 4. Tenant B MUST NOT be able to access Tenant A's product by ID
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authB.AccessToken);
        var crossTenantRes = await _client.GetAsync($"/api/v1/products/{prodA.Id}");
        Assert.Equal(HttpStatusCode.NotFound, crossTenantRes.StatusCode);

        // 5. Switch back to Tenant A: Connect Page -> Simulate Messenger -> AI replies with live price & stock
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authA.AccessToken);
        var chanRes = await _client.PostAsJsonAsync("/api/v1/integrations/channels/meta",
            new ConnectMetaPageRequest($"page_{Guid.NewGuid():N}", "Chattogram Wear FB", "DEMO_TOKEN_123", true));
        Assert.Equal(HttpStatusCode.OK, chanRes.StatusCode);
        var channel = (await chanRes.Content.ReadFromJsonAsync<ConnectedChannelDto>())!;

        var simRes = await _client.PostAsJsonAsync("/api/v1/integrations/meta/simulate-message",
            new SimulateWebhookMessageRequest(channel.Id, "psid_cust_99", "Kamrul Hasan", "Apnader black color-er shirt ache?"));
        Assert.Equal(HttpStatusCode.OK, simRes.StatusCode);

        var convs = await _client.GetFromJsonAsync<List<ConversationListItemDto>>("/api/v1/conversations");
        Assert.NotNull(convs);
        Assert.Single(convs);

        var detail = await _client.GetFromJsonAsync<ConversationDetailDto>($"/api/v1/conversations/{convs[0].Id}");
        Assert.NotNull(detail);
        Assert.True(detail.Messages.Count >= 2); // Customer inbound + AI outbound
        Assert.Contains(detail.Messages, m => m.SenderType == "Ai" && m.Content.Contains("1,250"));

        // 6. Human takeover pauses AI when agent replies
        var agentReply = await _client.PostAsJsonAsync($"/api/v1/conversations/{convs[0].Id}/messages",
            new SendMessageRequest("Sir, Size L ready to ship today!"));
        Assert.Equal(HttpStatusCode.OK, agentReply.StatusCode);

        var afterReply = await _client.GetFromJsonAsync<ConversationDetailDto>($"/api/v1/conversations/{convs[0].Id}");
        Assert.Equal("HumanHandling", afterReply!.Summary.HandlingMode);

        // 7. Create Order & verify stock deducted
        var orderRes = await _client.PostAsJsonAsync("/api/v1/orders", new CreateOrderRequest(
            detail.Summary.Customer.Id,
            convs[0].Id,
            [new CreateOrderItemRequest(prodA.Id, prodA.Variants[0].Id, 2)],
            new ShippingAddressDto("Kamrul Hasan", "01711002233", "Dhaka", "Mirpur", "Section 10"),
            70m, 0m, "Cod", null, "Urgent delivery"));
        Assert.Equal(HttpStatusCode.OK, orderRes.StatusCode);
        var order = (await orderRes.Content.ReadFromJsonAsync<OrderDto>())!;
        Assert.Equal(2570m, order.TotalAmount);

        var updatedProd = await _client.GetFromJsonAsync<ProductDto>($"/api/v1/products/{prodA.Id}");
        Assert.Equal(13, updatedProd!.TotalAvailableStock);

        // 8. AI Marketing Studio generation + draft + approval
        var genRes = await _client.PostAsJsonAsync("/api/v1/marketing/generate", new GenerateMarketingContentRequest(
            "Winter collection launch", prodA.Id, "Sales", "Young professionals", "Both", "Friendly", "Facebook"));
        Assert.Equal(HttpStatusCode.OK, genRes.StatusCode);
        var generated = (await genRes.Content.ReadFromJsonAsync<GeneratedMarketingContentDto>())!;
        Assert.False(string.IsNullOrWhiteSpace(generated.BanglaCaption));
    }

    [Fact]
    public async Task DynamicPricing_SuperAdmin_And_SubscriptionRestrictions_WorkEndToEnd()
    {
        // 1. Public plans endpoint works anonymously
        _client.DefaultRequestHeaders.Authorization = null;
        var publicPlans = await _client.GetFromJsonAsync<List<SubscriptionPlanDto>>("/api/v1/public/plans");
        Assert.NotNull(publicPlans);
        Assert.True(publicPlans.Count >= 4);

        // 2. Register a normal tenant owner -> must be forbidden from /api/v1/admin/*
        var reg = await _client.PostAsJsonAsync("/api/v1/auth/register",
            new RegisterRequest("Normal Owner", $"norm_{Guid.NewGuid():N}@shop.bd", "Pass@1234", "Normal Shop"));
        Assert.Equal(HttpStatusCode.OK, reg.StatusCode);
        var normalAuth = (await reg.Content.ReadFromJsonAsync<AuthResponse>())!;

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", normalAuth.AccessToken);
        var forbiddenRes = await _client.GetAsync("/api/v1/admin/plans");
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenRes.StatusCode);

        // 3. Login as seeded Platform Super Admin -> can update plan price and suspend tenant
        var adminLogin = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest("rezwan.aiub10@gmail.com", "Rezwan@Qai2026!"));
        Assert.Equal(HttpStatusCode.OK, adminLogin.StatusCode);
        var adminAuth = (await adminLogin.Content.ReadFromJsonAsync<AuthResponse>())!;

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminAuth.AccessToken);
        var starter = publicPlans.First(p => p.Name == "Starter");
        var updatePlanRes = await _client.PutAsJsonAsync($"/api/v1/admin/plans/{starter.Id}", new UpsertSubscriptionPlanRequest(
            starter.Name, "Updated Starter Tagline", 599m,
            starter.MaxChannels, starter.MaxTeamMembers, starter.MaxAiCredits, starter.MaxProducts,
            starter.AllowMarketingStudio, starter.AllowContentScheduling,
            starter.Features, starter.IsPopular, starter.DisplayOrder, starter.IsActive));
        Assert.Equal(HttpStatusCode.OK, updatePlanRes.StatusCode);

        // Public endpoint reflects updated price immediately
        var updatedPublic = await _client.GetFromJsonAsync<List<SubscriptionPlanDto>>("/api/v1/public/plans");
        Assert.Equal(599m, updatedPublic!.First(p => p.Name == "Starter").MonthlyPriceBdt);

        // 4. Suspend normal tenant -> normal tenant is blocked from creating products / generating marketing
        var suspendRes = await _client.PutAsJsonAsync(
            $"/api/v1/admin/tenants/{normalAuth.ActiveWorkspace.Id}/subscription",
            new UpdateTenantSubscriptionRequest(starter.Id, "Suspended", null, true));
        Assert.Equal(HttpStatusCode.OK, suspendRes.StatusCode);

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", normalAuth.AccessToken);
        var blockedGen = await _client.PostAsJsonAsync("/api/v1/marketing/generate", new GenerateMarketingContentRequest(
            "Eid Offer", null, "Sales", "Youth", "Both", "Friendly", "Facebook"));
        Assert.Equal(HttpStatusCode.Forbidden, blockedGen.StatusCode);
    }
}
