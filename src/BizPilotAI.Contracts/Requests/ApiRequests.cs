namespace BizPilotAI.Contracts.Requests;

// Auth
public sealed record RegisterRequest(string FullName, string Email, string Password, string WorkspaceName, string BusinessType = "F-Commerce");
public sealed record LoginRequest(string Email, string Password, Guid? WorkspaceId = null);
public sealed record RefreshTokenRequest(string RefreshToken, Guid? WorkspaceId = null);
public sealed record ForgotPasswordRequest(string Email);
public sealed record ResetPasswordRequest(string Email, string Token, string NewPassword);

// Workspaces & Team
public sealed record CreateWorkspaceRequest(string Name, string BusinessType = "F-Commerce", string DefaultLanguage = "bn", string Currency = "BDT", string TimeZone = "Asia/Dhaka");
public sealed record UpdateWorkspaceRequest(string Name, string BusinessType, string DefaultLanguage, string Currency, string TimeZone);
public sealed record InviteMemberRequest(string Email, string FullName, string RoleName);
public sealed record UpdateMemberRoleRequest(string RoleName);

// Integrations (Meta)
public sealed record ConnectMetaPageRequest(string ExternalPageId, string PageName, string AccessToken, bool SubscribeWebhook = true);
public sealed record CompleteMetaSelectionRequest(string SelectionKey, List<string> PageIds);
public sealed record SimulateWebhookMessageRequest(Guid ConnectedChannelId, string SenderExternalId, string SenderName, string MessageText, string? ExternalMessageId = null);

// Inbox & Messaging
public sealed record SendMessageRequest(string Content, string MessageType = "Text", string? AttachmentUrl = null);
public sealed record AssignConversationRequest(Guid AssignedToUserId);
public sealed record UpdateConversationStatusRequest(string Status);
public sealed record AddConversationNoteRequest(string Note);

// AI Agents & Knowledge
public sealed record UpsertAiAgentRequest(
    string Name,
    string SystemPrompt,
    string Language,
    string Tone,
    bool IsEnabled,
    bool HumanHandoffEnabled,
    decimal ConfidenceThreshold,
    List<string>? EnabledTools = null);

public sealed record TestAiAgentRequest(string Message, Guid? ConversationId = null);
public sealed record CreateKnowledgeSourceRequest(string Name, string SourceType, string Content, string? SourceUrl = null);

// Catalog & Inventory
public sealed record CreateCategoryRequest(string Name, Guid? ParentCategoryId = null);
public sealed record CreateProductVariantRequest(string Sku, string? Size, string? Color, decimal? PriceOverride, int InitialStock, int LowStockThreshold = 5);
public sealed record UpsertProductRequest(
    string Name,
    string Description,
    string Sku,
    decimal Price,
    decimal? DiscountPrice,
    Guid? CategoryId,
    string? ImageUrl,
    bool IsActive,
    List<CreateProductVariantRequest>? Variants = null);

public sealed record AdjustInventoryRequest(Guid ProductVariantId, int QuantityDelta, string TransactionType = "Adjustment", string? Notes = null);
public sealed record CsvImportProductsRequest(string CsvContent);

// CRM & Orders
public sealed record CreateLeadRequest(
    Guid? CustomerId,
    string? CustomerName,
    string? PhoneNumber,
    Guid? ConversationId,
    string LeadSource,
    Guid? InterestedProductId,
    Guid? AssignedToUserId,
    string? Notes,
    DateTimeOffset? FollowUpAt);

public sealed record UpdateLeadStatusRequest(string Status, string? Notes = null, DateTimeOffset? FollowUpAt = null);

public sealed record ShippingAddressDto(
    string FullName,
    string PhoneNumber,
    string District,
    string Area,
    string AddressLine);

public sealed record CreateOrderItemRequest(Guid ProductId, Guid? ProductVariantId, int Quantity);

public sealed record CreateOrderRequest(
    Guid? CustomerId,
    Guid? ConversationId,
    List<CreateOrderItemRequest> Items,
    ShippingAddressDto ShippingAddress,
    decimal DeliveryCharge,
    decimal DiscountAmount,
    string PaymentMethod = "Cod",
    string? PaymentReference = null,
    string? Notes = null);

public sealed record UpdateOrderStatusRequest(string Status, string? PaymentStatus = null, string? PaymentReference = null);

// Marketing & Publishing
public sealed record UpsertBrandProfileRequest(
    string BusinessName,
    string Industry,
    string Description,
    string TargetAudience,
    string BrandVoice,
    string DefaultLanguage,
    List<string> BrandColors,
    string? LogoUrl,
    string? ContentGuidelines);

public sealed record GenerateMarketingContentRequest(
    string Topic,
    Guid? ProductId,
    string CampaignObjective,
    string TargetAudience,
    string Language,
    string Tone,
    string Platform);

public sealed record CreateContentPostRequest(
    string Title,
    string? Headline,
    string Caption,
    string? CallToAction,
    List<string> Hashtags,
    string? ImagePrompt,
    string? CreativeUrl,
    string Platform,
    Guid? ProductId = null,
    Guid? CampaignId = null);

public sealed record UpdateContentPostRequest(
    string Title,
    string? Headline,
    string Caption,
    string? CallToAction,
    List<string> Hashtags,
    string? ImagePrompt,
    string? CreativeUrl,
    string Platform);

public sealed record ApproveContentRequest(bool Approve, string? Comments = null);
public sealed record ScheduleContentPostRequest(Guid ConnectedChannelId, DateTimeOffset ScheduledAt);

// Automation Rules
public sealed record CreateAutomationRuleRequest(string Name, string TriggerType, string ConditionsJson, string ActionsJson, bool IsEnabled = true);

// Platform Admin (Pricing & Tenant Subscriptions)
public sealed record UpsertSubscriptionPlanRequest(
    string Name,
    string Tagline,
    decimal MonthlyPriceBdt,
    int MaxChannels,
    int MaxTeamMembers,
    int MaxAiCredits,
    int MaxProducts,
    bool AllowMarketingStudio,
    bool AllowContentScheduling,
    List<string> Features,
    bool IsPopular,
    int DisplayOrder,
    bool IsActive);

public sealed record UpdateTenantSubscriptionRequest(
    Guid SubscriptionPlanId,
    string Status,
    int? ExtendDays,
    bool IsTenantActive);
