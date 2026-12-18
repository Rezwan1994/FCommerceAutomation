using BizPilotAI.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BizPilotAI.Application.Abstractions;

public interface IApplicationDbContext
{
    DbSet<User> Users { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<Tenant> Tenants { get; }
    DbSet<TenantMember> TenantMembers { get; }
    DbSet<Role> Roles { get; }
    DbSet<Permission> Permissions { get; }
    DbSet<RolePermission> RolePermissions { get; }

    DbSet<ConnectedChannel> ConnectedChannels { get; }
    DbSet<ChannelCredential> ChannelCredentials { get; }
    DbSet<WebhookEvent> WebhookEvents { get; }

    DbSet<Customer> Customers { get; }
    DbSet<CustomerIdentity> CustomerIdentities { get; }
    DbSet<Conversation> Conversations { get; }
    DbSet<Message> Messages { get; }
    DbSet<ConversationNote> ConversationNotes { get; }
    DbSet<ConversationAssignment> ConversationAssignments { get; }

    DbSet<AiAgent> AiAgents { get; }
    DbSet<AiAgentTool> AiAgentTools { get; }
    DbSet<KnowledgeSource> KnowledgeSources { get; }
    DbSet<KnowledgeChunk> KnowledgeChunks { get; }
    DbSet<AiUsageLog> AiUsageLogs { get; }
    DbSet<AiAgentMemory> AiAgentMemories { get; }

    DbSet<ProductCategory> ProductCategories { get; }
    DbSet<Product> Products { get; }
    DbSet<ProductVariant> ProductVariants { get; }
    DbSet<Inventory> Inventories { get; }
    DbSet<InventoryTransaction> InventoryTransactions { get; }

    DbSet<Lead> Leads { get; }
    DbSet<Order> Orders { get; }
    DbSet<OrderItem> OrderItems { get; }

    DbSet<BrandProfile> BrandProfiles { get; }
    DbSet<MarketingCampaign> MarketingCampaigns { get; }
    DbSet<ContentPost> ContentPosts { get; }
    DbSet<ContentApproval> ContentApprovals { get; }
    DbSet<ScheduledPost> ScheduledPosts { get; }

    DbSet<SubscriptionPlan> SubscriptionPlans { get; }
    DbSet<TenantSubscription> TenantSubscriptions { get; }
    DbSet<UsageRecord> UsageRecords { get; }
    DbSet<AuditLog> AuditLogs { get; }
    DbSet<AutomationRule> AutomationRules { get; }
    DbSet<OutboxMessage> OutboxMessages { get; }
    DbSet<Notification> Notifications { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
