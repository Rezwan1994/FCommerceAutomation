using BizPilotAI.Application.Common;
using BizPilotAI.Domain.Entities;
using BizPilotAI.Infrastructure.Identity;
using BizPilotAI.Infrastructure.Integrations;
using BizPilotAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace BizPilotAI.UnitTests;

public sealed class SecurityAndDomainTests
{
    [Fact]
    public void SecretProtector_EncryptsAndDecryptsAccessToken()
    {
        var protector = new AesGcmSecretProtector(Options.Create(new SecurityOptions
        {
            TokenEncryptionKey = "UnitTestSuperSecretKey32BytesMin!",
            KeyVersion = "v1"
        }));

        const string token = "EAA_META_PAGE_SECRET_TOKEN_123456";
        var encrypted = protector.Encrypt(token);

        Assert.NotEqual(token, encrypted);
        Assert.StartsWith("v1:", encrypted);
        Assert.Equal(token, protector.Decrypt(encrypted));
    }

    [Fact]
    public void PasswordHasher_HashesAndVerifiesCorrectly()
    {
        var hasher = new Pbkdf2PasswordHasher();
        var hash = hasher.Hash("Dhaka@2026!");

        Assert.True(hasher.Verify("Dhaka@2026!", hash));
        Assert.False(hasher.Verify("WrongPassword", hash));
    }

    [Theory]
    [InlineData("01712345678", "+8801712345678")]
    [InlineData("01712-345-678", "+8801712345678")]
    [InlineData("8801812345678", "+8801812345678")]
    [InlineData("+8801912345678", "+8801912345678")]
    public void BangladeshPhoneNormalizer_NormalizesToE164(string input, string expected)
    {
        Assert.Equal(expected, BangladeshPhoneNormalizer.Normalize(input));
    }

    [Fact]
    public void MetaWebhookSignature_ValidatesHmacSha256ConstantTime()
    {
        var client = new MetaGraphClient(
            new HttpClient(),
            Options.Create(new MetaOptions { AppSecret = "my_meta_app_secret" }),
            NullLogger<MetaGraphClient>.Instance);

        const string payload = """{"object":"page","entry":[]}""";
        var key = System.Text.Encoding.UTF8.GetBytes("my_meta_app_secret");
        var hash = System.Security.Cryptography.HMACSHA256.HashData(key, System.Text.Encoding.UTF8.GetBytes(payload));
        var validSig = "sha256=" + Convert.ToHexString(hash).ToLowerInvariant();

        Assert.True(client.ValidateWebhookSignature(payload, validSig));
        Assert.False(client.ValidateWebhookSignature(payload, "sha256=0000000000000000"));
        Assert.False(client.ValidateWebhookSignature(payload, null));
    }

    [Fact]
    public async Task DbContext_GlobalQueryFilter_EnforcesTenantIsolation()
    {
        var dbName = $"TenantIsolation_{Guid.NewGuid():N}";
        var options = new DbContextOptionsBuilder<BizPilotDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();

        var ctxA = new TenantContext();
        ctxA.SetSystemTenantScope(tenantA);
        await using (var dbA = new BizPilotDbContext(options, ctxA))
        {
            dbA.Products.Add(new Product { Name = "Tenant A Shirt", Sku = "A-001", Price = 1200 });
            await dbA.SaveChangesAsync();
        }

        var ctxB = new TenantContext();
        ctxB.SetSystemTenantScope(tenantB);
        await using (var dbB = new BizPilotDbContext(options, ctxB))
        {
            dbB.Products.Add(new Product { Name = "Tenant B Shoes", Sku = "B-001", Price = 2500 });
            await dbB.SaveChangesAsync();

            var visibleToB = await dbB.Products.ToListAsync();
            Assert.Single(visibleToB);
            Assert.Equal("Tenant B Shoes", visibleToB[0].Name);
        }

        // Verify Tenant A still only sees Tenant A's product
        await using (var dbA2 = new BizPilotDbContext(options, ctxA))
        {
            var visibleToA = await dbA2.Products.ToListAsync();
            Assert.Single(visibleToA);
            Assert.Equal("Tenant A Shirt", visibleToA[0].Name);
        }
    }
}
