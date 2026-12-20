namespace BizPilotAI.Contracts.Responses;

public sealed record AuthResponse(
    string AccessToken,
    string RefreshToken,
    DateTimeOffset ExpiresAt,
    UserProfileDto User,
    WorkspaceSummaryDto ActiveWorkspace,
    List<WorkspaceSummaryDto> Workspaces);

public sealed record UserProfileDto(
    Guid Id,
    string FullName,
    string Email,
    bool IsEmailVerified,
    bool IsPlatformSuperAdmin);

public sealed record WorkspaceSummaryDto(
    Guid Id,
    string Name,
    string Slug,
    string BusinessType,
    string DefaultLanguage,
    string Currency,
    string TimeZone,
    string Role,
    List<string> Permissions);

public sealed record WorkspaceMemberDto(
    Guid MemberId,
    Guid UserId,
    string FullName,
    string Email,
    string RoleName,
    string Status,
    DateTimeOffset JoinedAt);

public sealed record ConnectedChannelDto(
    Guid Id,
    string ChannelType,
    string ExternalAccountId,
    string AccountName,
    string ConnectionStatus,
    bool WebhookSubscribed,
    DateTimeOffset ConnectedAt,
    DateTimeOffset? DisconnectedAt);

public sealed record MetaConnectUrlResponse(string AuthorizationUrl, string State);
public sealed record MetaSelectablePageDto(string PageId, string Name, bool AlreadyConnectedHere);
public sealed record MetaPendingSelectionResponse(string SelectionKey, int MaxChannels, int CurrentlyConnected, List<MetaSelectablePageDto> Pages);

public sealed record CustomerSummaryDto(
    Guid Id,
    string DisplayName,
    string? PhoneNumber,
    string? Email,
    string? District,
    string? Area,
    List<string> Labels);

public sealed record ConversationListItemDto(
    Guid Id,
    Guid ConnectedChannelId,
    string ChannelName,
    CustomerSummaryDto Customer,
    string Status,
    string HandlingMode,
    Guid? AssignedToUserId,
    string? AssignedToName,
    int UnreadCount,
    string? LastMessagePreview,
    DateTimeOffset LastMessageAt);

public sealed record MessageDto(
    Guid Id,
    Guid ConversationId,
    string? ExternalMessageId,
    string Direction,
    string MessageType,
    string Content,
    string? AttachmentUrl,
    string DeliveryStatus,
    string SenderType,
    Guid? SenderUserId,
    DateTimeOffset CreatedAt);

public sealed record ConversationNoteDto(
    Guid Id,
    Guid ConversationId,
    Guid UserId,
    string AuthorName,
    string Note,
    DateTimeOffset CreatedAt);

public sealed record ConversationDetailDto(
    ConversationListItemDto Summary,
    List<MessageDto> Messages,
    List<ConversationNoteDto> Notes,
    List<OrderDto> RecentOrders);

public sealed record AiAgentDto(
    Guid Id,
    string Name,
    string SystemPrompt,
    string Language,
    string Tone,
    bool IsEnabled,
    bool HumanHandoffEnabled,
    decimal ConfidenceThreshold,
    List<string> EnabledTools,
    DateTimeOffset CreatedAt);

public sealed record AiAttachmentDto(string Title, string ImageUrl, string? Subtitle = null);

public sealed record AiOrderReceiptDto(
    string OrderNumber,
    string CustomerName,
    string ProductName,
    string? ProductImageUrl,
    int Quantity,
    decimal UnitPrice,
    decimal SubTotal,
    decimal DeliveryCharge,
    decimal TotalAmount,
    string PaymentMethod,
    string StreetAddress,
    string District);

public sealed record AiTestResponse(
    string Reply,
    bool EscalatedToHuman,
    List<string> ToolsInvoked,
    List<string> KnowledgeSourcesUsed,
    string Provider,
    string Model,
    int InputTokens,
    int OutputTokens,
    List<AiAttachmentDto>? Attachments = null,
    List<string>? QuickReplies = null,
    AiOrderReceiptDto? OrderReceipt = null);

public sealed record KnowledgeSourceDto(
    Guid Id,
    string Name,
    string SourceType,
    string ProcessingStatus,
    int ChunkCount,
    string? SourceUrl,
    DateTimeOffset CreatedAt);

public sealed record ProductVariantDto(
    Guid Id,
    string Sku,
    string? Size,
    string? Color,
    decimal? PriceOverride,
    int AvailableQuantity,
    int ReservedQuantity,
    int LowStockThreshold,
    bool IsLowStock,
    bool IsActive);

public sealed record ProductDto(
    Guid Id,
    Guid? CategoryId,
    string? CategoryName,
    string Name,
    string Description,
    string Sku,
    decimal Price,
    decimal? DiscountPrice,
    string? ImageUrl,
    bool IsActive,
    int TotalAvailableStock,
    List<ProductVariantDto> Variants,
    DateTimeOffset CreatedAt);

public sealed record ProductCategoryDto(Guid Id, string Name, Guid? ParentCategoryId);

public sealed record CsvImportResultDto(int ImportedProducts, int ImportedVariants, List<string> Errors);

public sealed record InventoryTransactionDto(
    Guid Id,
    Guid ProductVariantId,
    string Sku,
    string ProductName,
    string TransactionType,
    int Quantity,
    string ReferenceType,
    string? ReferenceId,
    string? Notes,
    DateTimeOffset CreatedAt);

public sealed record LeadDto(
    Guid Id,
    Guid CustomerId,
    string CustomerName,
    string? CustomerPhone,
    Guid? ConversationId,
    string LeadSource,
    string Status,
    Guid? InterestedProductId,
    string? InterestedProductName,
    Guid? AssignedToUserId,
    string? Notes,
    DateTimeOffset? FollowUpAt,
    DateTimeOffset CreatedAt);

public sealed record OrderItemDto(
    Guid Id,
    Guid ProductId,
    Guid? ProductVariantId,
    string ProductNameSnapshot,
    string Sku,
    int Quantity,
    decimal UnitPrice,
    decimal TotalPrice);

public sealed record OrderDto(
    Guid Id,
    Guid CustomerId,
    string CustomerName,
    string? CustomerPhone,
    string OrderNumber,
    string Status,
    decimal SubTotal,
    decimal DiscountAmount,
    decimal DeliveryCharge,
    decimal TotalAmount,
    string PaymentMethod,
    string PaymentStatus,
    string? PaymentReference,
    string ShippingAddressJson,
    string? Notes,
    List<OrderItemDto> Items,
    DateTimeOffset CreatedAt);

public sealed record BrandProfileDto(
    Guid Id,
    string BusinessName,
    string Industry,
    string Description,
    string TargetAudience,
    string BrandVoice,
    string DefaultLanguage,
    List<string> BrandColors,
    string? LogoUrl,
    string? ContentGuidelines);

public sealed record GeneratedMarketingContentDto(
    string Title,
    string Headline,
    string BanglaCaption,
    string EnglishCaption,
    List<string> Hashtags,
    string CallToAction,
    string ImagePrompt,
    string Platform,
    string Provider,
    string Model);

public sealed record ContentPostDto(
    Guid Id,
    string Title,
    string? Headline,
    string Caption,
    string? CallToAction,
    List<string> Hashtags,
    string? ImagePrompt,
    string? CreativeUrl,
    string Platform,
    string Status,
    DateTimeOffset? ScheduledAt,
    DateTimeOffset? PublishedAt,
    string? ExternalPostId,
    string? LastError,
    DateTimeOffset CreatedAt);

public sealed record AnalyticsOverviewDto(
    int TotalConversations,
    int OpenConversations,
    int AiHandledConversations,
    int HumanHandledConversations,
    int LeadsGenerated,
    int OrdersCreated,
    decimal TotalOrderValueBdt,
    int TotalProducts,
    int LowStockVariants,
    int TotalAiRequests,
    int TotalAiTokensUsed,
    decimal EstimatedAiCostUsd,
    int MarketingDrafts,
    int PublishedPosts,
    int FailedPublishingJobs,
    SubscriptionUsageDto Subscription);

public sealed record SubscriptionUsageDto(
    string PlanName,
    decimal MonthlyPriceBdt,
    int ConnectedChannelsUsed,
    int MaxChannels,
    int TeamMembersUsed,
    int MaxTeamMembers,
    int ProductsUsed,
    int MaxProducts,
    int AiCreditsUsed,
    int MaxAiCredits,
    string Status = "Active",
    DateTimeOffset? EndDate = null);

public sealed record AutomationRuleDto(
    Guid Id,
    string Name,
    string TriggerType,
    string ConditionsJson,
    string ActionsJson,
    bool IsEnabled,
    DateTimeOffset CreatedAt);

public sealed record SubscriptionPlanDto(
    Guid Id,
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

public sealed record AdminTenantSummaryDto(
    Guid TenantId,
    string Name,
    string Slug,
    string BusinessType,
    bool IsActive,
    string OwnerEmail,
    Guid? SubscriptionPlanId,
    string PlanName,
    string SubscriptionStatus,
    DateTimeOffset? SubscriptionEndDate,
    int ConnectedChannelsCount,
    int ProductsCount,
    int AiCreditsUsedThisMonth,
    DateTimeOffset CreatedAt);

public sealed record ApiErrorResponse(string Code, string Message, IDictionary<string, string[]>? Errors = null);
