namespace BizPilotAI.Domain.Constants;

public static class SystemRoles
{
    public const string PlatformSuperAdmin = "PlatformSuperAdmin";
    public const string BusinessOwner = "BusinessOwner";
    public const string BusinessAdmin = "BusinessAdmin";
    public const string SalesAgent = "SalesAgent";
    public const string SupportAgent = "SupportAgent";
    public const string MarketingManager = "MarketingManager";
}

public static class Permissions
{
    public const string WorkspaceManage = "workspace.manage";
    public const string TeamManage = "team.manage";
    public const string IntegrationsManage = "integrations.manage";
    public const string InboxRead = "inbox.read";
    public const string InboxReply = "inbox.reply";
    public const string InboxAssign = "inbox.assign";
    public const string AiManage = "ai.manage";
    public const string CatalogRead = "catalog.read";
    public const string CatalogWrite = "catalog.write";
    public const string CrmManage = "crm.manage";
    public const string OrdersManage = "orders.manage";
    public const string MarketingCreate = "marketing.create";
    public const string MarketingApprove = "marketing.approve";
    public const string MarketingPublish = "marketing.publish";
    public const string AnalyticsRead = "analytics.read";
    public const string BillingManage = "billing.manage";
    public const string PlatformAdmin = "platform.admin";
}
