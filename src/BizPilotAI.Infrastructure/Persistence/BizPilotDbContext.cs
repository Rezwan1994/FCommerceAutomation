using System.Linq.Expressions;
using BizPilotAI.Application.Abstractions;
using BizPilotAI.Domain.Common;
using BizPilotAI.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BizPilotAI.Infrastructure.Persistence;

public class BizPilotDbContext : DbContext, IApplicationDbContext
{
    private readonly ITenantContext _tenantContext;

    public BizPilotDbContext(
        DbContextOptions<BizPilotDbContext> options,
        ITenantContext tenantContext) : base(options)
    {
        _tenantContext = tenantContext;
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<TenantMember> TenantMembers => Set<TenantMember>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();

    public DbSet<ConnectedChannel> ConnectedChannels => Set<ConnectedChannel>();
    public DbSet<ChannelCredential> ChannelCredentials => Set<ChannelCredential>();
    public DbSet<WebhookEvent> WebhookEvents => Set<WebhookEvent>();

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<CustomerIdentity> CustomerIdentities => Set<CustomerIdentity>();
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<ConversationNote> ConversationNotes => Set<ConversationNote>();
    public DbSet<ConversationAssignment> ConversationAssignments => Set<ConversationAssignment>();

    public DbSet<AiAgent> AiAgents => Set<AiAgent>();
    public DbSet<AiAgentTool> AiAgentTools => Set<AiAgentTool>();
    public DbSet<KnowledgeSource> KnowledgeSources => Set<KnowledgeSource>();
    public DbSet<KnowledgeChunk> KnowledgeChunks => Set<KnowledgeChunk>();
    public DbSet<AiUsageLog> AiUsageLogs => Set<AiUsageLog>();
    public DbSet<AiAgentMemory> AiAgentMemories => Set<AiAgentMemory>();

    public DbSet<ProductCategory> ProductCategories => Set<ProductCategory>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductVariant> ProductVariants => Set<ProductVariant>();
    public DbSet<Inventory> Inventories => Set<Inventory>();
    public DbSet<InventoryTransaction> InventoryTransactions => Set<InventoryTransaction>();

    public DbSet<Lead> Leads => Set<Lead>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    public DbSet<BrandProfile> BrandProfiles => Set<BrandProfile>();
    public DbSet<MarketingCampaign> MarketingCampaigns => Set<MarketingCampaign>();
    public DbSet<ContentPost> ContentPosts => Set<ContentPost>();
    public DbSet<ContentApproval> ContentApprovals => Set<ContentApproval>();
    public DbSet<ScheduledPost> ScheduledPosts => Set<ScheduledPost>();

    public DbSet<SubscriptionPlan> SubscriptionPlans => Set<SubscriptionPlan>();
    public DbSet<TenantSubscription> TenantSubscriptions => Set<TenantSubscription>();
    public DbSet<UsageRecord> UsageRecords => Set<UsageRecord>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<AutomationRule> AutomationRules => Set<AutomationRule>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Identity & Tenancy
        modelBuilder.Entity<User>(e =>
        {
            e.HasIndex(x => x.NormalizedEmail).IsUnique();
            e.Property(x => x.FullName).HasMaxLength(150);
            e.Property(x => x.Email).HasMaxLength(255);
            e.Property(x => x.NormalizedEmail).HasMaxLength(255);
        });

        modelBuilder.Entity<RefreshToken>(e =>
        {
            e.HasIndex(x => x.TokenHash).IsUnique();
            e.HasOne(x => x.User).WithMany(u => u.RefreshTokens).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Tenant>(e =>
        {
            e.HasIndex(x => x.Slug).IsUnique();
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.Slug).HasMaxLength(150);
            e.Property(x => x.BusinessType).HasMaxLength(100);
            e.Property(x => x.DefaultLanguage).HasMaxLength(10);
            e.Property(x => x.Currency).HasMaxLength(3);
            e.Property(x => x.TimeZone).HasMaxLength(100);
        });

        modelBuilder.Entity<TenantMember>(e =>
        {
            e.HasIndex(x => new { x.TenantId, x.UserId }).IsUnique();
            e.HasOne(x => x.Tenant).WithMany(t => t.Members).HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.User).WithMany(u => u.Memberships).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Role).WithMany().HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
        });

        modelBuilder.Entity<Role>(e =>
        {
            e.HasIndex(x => x.Name).IsUnique();
            e.Property(x => x.Name).HasMaxLength(100);
        });

        modelBuilder.Entity<Permission>(e =>
        {
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Code).HasMaxLength(100);
        });

        modelBuilder.Entity<RolePermission>(e =>
        {
            e.HasKey(x => new { x.RoleId, x.PermissionId });
            e.HasOne(x => x.Role).WithMany(r => r.RolePermissions).HasForeignKey(x => x.RoleId);
            e.HasOne(x => x.Permission).WithMany(p => p.RolePermissions).HasForeignKey(x => x.PermissionId);
        });

        // Integrations
        modelBuilder.Entity<ConnectedChannel>(e =>
        {
            e.HasIndex(x => new { x.ChannelType, x.ExternalAccountId }).IsUnique();
            e.Property(x => x.ChannelType).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.ConnectionStatus).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.ExternalAccountId).HasMaxLength(150);
            e.Property(x => x.AccountName).HasMaxLength(200);
        });

        modelBuilder.Entity<ChannelCredential>(e =>
        {
            e.HasIndex(x => x.ConnectedChannelId).IsUnique();
            e.HasOne(x => x.ConnectedChannel).WithOne(c => c.Credential).HasForeignKey<ChannelCredential>(x => x.ConnectedChannelId).OnDelete(DeleteBehavior.Cascade);
            e.Property(x => x.EncryptionKeyVersion).HasMaxLength(30);
            e.HasQueryFilter(x => _tenantContext.BypassTenantFilter || x.ConnectedChannel.TenantId == _tenantContext.TenantId);
        });

        modelBuilder.Entity<WebhookEvent>(e =>
        {
            e.HasIndex(x => new { x.Provider, x.EventKey }).IsUnique();
            e.HasIndex(x => x.ProcessingStatus);
            e.Property(x => x.Provider).HasMaxLength(30);
            e.Property(x => x.EventKey).HasMaxLength(255);
            e.Property(x => x.EventType).HasMaxLength(100);
            e.Property(x => x.ProcessingStatus).HasConversion<string>().HasMaxLength(30);
        });

        // Messaging & Inbox
        modelBuilder.Entity<Customer>(e =>
        {
            e.Property(x => x.DisplayName).HasMaxLength(200);
            e.Property(x => x.PhoneNumber).HasMaxLength(30);
            e.Property(x => x.Email).HasMaxLength(255);
        });

        modelBuilder.Entity<CustomerIdentity>(e =>
        {
            e.HasIndex(x => new { x.TenantId, x.ChannelType, x.ConnectedChannelId, x.ExternalUserId }).IsUnique();
            e.Property(x => x.ChannelType).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.ExternalUserId).HasMaxLength(200);
        });

        modelBuilder.Entity<Conversation>(e =>
        {
            e.HasIndex(x => new { x.TenantId, x.LastMessageAt });
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.HandlingMode).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.ExternalConversationId).HasMaxLength(200);
        });

        modelBuilder.Entity<Message>(e =>
        {
            e.HasIndex(x => new { x.TenantId, x.ConversationId, x.CreatedAt });
            e.Property(x => x.Direction).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.MessageType).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.DeliveryStatus).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.SenderType).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.ExternalMessageId).HasMaxLength(200);
        });

        // AI & Knowledge
        modelBuilder.Entity<AiAgent>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(150);
            e.Property(x => x.Language).HasMaxLength(20);
            e.Property(x => x.Tone).HasMaxLength(50);
            e.Property(x => x.ConfidenceThreshold).HasPrecision(5, 2);
        });

        modelBuilder.Entity<AiAgentTool>(e =>
        {
            e.HasIndex(x => new { x.AiAgentId, x.ToolCode }).IsUnique();
            e.Property(x => x.ToolCode).HasMaxLength(100);
        });

        modelBuilder.Entity<KnowledgeSource>(e =>
        {
            e.Property(x => x.SourceType).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.ProcessingStatus).HasConversion<string>().HasMaxLength(30);
        });

        modelBuilder.Entity<AiUsageLog>(e =>
        {
            e.Property(x => x.EstimatedCost).HasPrecision(18, 6);
        });

        // Catalog & Inventory
        modelBuilder.Entity<Product>(e =>
        {
            e.HasIndex(x => new { x.TenantId, x.Sku }).IsUnique();
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.Sku).HasMaxLength(100);
            e.Property(x => x.Price).HasPrecision(18, 2);
            e.Property(x => x.DiscountPrice).HasPrecision(18, 2);
        });

        modelBuilder.Entity<ProductVariant>(e =>
        {
            e.HasIndex(x => new { x.TenantId, x.Sku }).IsUnique();
            e.Property(x => x.Sku).HasMaxLength(100);
            e.Property(x => x.PriceOverride).HasPrecision(18, 2);
            e.HasOne(x => x.Inventory).WithOne(i => i.ProductVariant).HasForeignKey<Inventory>(i => i.ProductVariantId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Inventory>(e =>
        {
            e.HasIndex(x => x.ProductVariantId).IsUnique();
        });

        modelBuilder.Entity<InventoryTransaction>(e =>
        {
            e.Property(x => x.TransactionType).HasConversion<string>().HasMaxLength(30);
        });

        // CRM & Orders
        modelBuilder.Entity<Lead>(e =>
        {
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
        });

        modelBuilder.Entity<Order>(e =>
        {
            e.HasIndex(x => new { x.TenantId, x.OrderNumber }).IsUnique();
            e.Property(x => x.OrderNumber).HasMaxLength(50);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.PaymentMethod).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.PaymentStatus).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.SubTotal).HasPrecision(18, 2);
            e.Property(x => x.DiscountAmount).HasPrecision(18, 2);
            e.Property(x => x.DeliveryCharge).HasPrecision(18, 2);
            e.Property(x => x.TotalAmount).HasPrecision(18, 2);
        });

        modelBuilder.Entity<OrderItem>(e =>
        {
            e.Property(x => x.UnitPrice).HasPrecision(18, 2);
            e.Property(x => x.TotalPrice).HasPrecision(18, 2);
        });

        // Marketing & Publishing
        modelBuilder.Entity<ContentPost>(e =>
        {
            e.Property(x => x.Title).HasMaxLength(250);
            e.Property(x => x.Platform).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
        });

        modelBuilder.Entity<ContentApproval>(e =>
        {
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
        });

        modelBuilder.Entity<ScheduledPost>(e =>
        {
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
            e.HasIndex(x => new { x.Status, x.ScheduledAt });
        });

        // Billing & Platform
        modelBuilder.Entity<SubscriptionPlan>(e =>
        {
            e.HasIndex(x => x.Name).IsUnique();
            e.Property(x => x.MonthlyPriceBdt).HasPrecision(18, 2);
        });

        modelBuilder.Entity<TenantSubscription>(e =>
        {
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
        });

        modelBuilder.Entity<UsageRecord>(e =>
        {
            e.Property(x => x.Quantity).HasPrecision(18, 4);
            e.Property(x => x.UnitCost).HasPrecision(18, 6);
        });

        modelBuilder.Entity<AutomationRule>(e =>
        {
            e.Property(x => x.TriggerType).HasConversion<string>().HasMaxLength(50);
        });

        modelBuilder.Entity<OutboxMessage>(e =>
        {
            e.HasIndex(x => new { x.Status, x.CreatedAt });
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
        });

        // Apply Global Tenant Query Filters on all ITenantEntity types
        ApplyGlobalTenantFilters(modelBuilder);
    }

    private void ApplyGlobalTenantFilters(ModelBuilder modelBuilder)
    {
        var method = typeof(BizPilotDbContext)
            .GetMethod(nameof(SetTenantFilter), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(ITenantEntity).IsAssignableFrom(entityType.ClrType))
            {
                method.MakeGenericMethod(entityType.ClrType).Invoke(this, [modelBuilder]);
            }
        }
    }

    private void SetTenantFilter<TEntity>(ModelBuilder modelBuilder) where TEntity : class, ITenantEntity
    {
        modelBuilder.Entity<TEntity>().HasQueryFilter(e =>
            _tenantContext.BypassTenantFilter || e.TenantId == _tenantContext.TenantId);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<ITenantEntity>())
        {
            if (entry.State == EntityState.Added && entry.Entity.TenantId == Guid.Empty)
            {
                if (_tenantContext.TenantId == Guid.Empty)
                {
                    throw new InvalidOperationException(
                        $"Cannot persist tenant-scoped entity '{entry.Entity.GetType().Name}' without an active TenantId.");
                }
                entry.Entity.TenantId = _tenantContext.TenantId;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
