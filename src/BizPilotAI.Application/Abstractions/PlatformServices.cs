using BizPilotAI.Contracts.Responses;

namespace BizPilotAI.Application.Abstractions;

public sealed record MetaPageInfo(string PageId, string Name, string AccessToken);
public sealed record MetaSendResult(bool Success, string? ExternalMessageId, string? ErrorMessage);
public sealed record MetaPublishResult(bool Success, string? ExternalPostId, string? ErrorMessage);

public sealed record MetaCarouselCard(string Title, string? Subtitle, string ImageUrl);

public sealed record MetaOrderReceipt(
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

public interface IMetaGraphClient
{
    string BuildOAuthUrl(string state);
    Task<List<MetaPageInfo>> ExchangeCodeAndGetPagesAsync(string code, CancellationToken cancellationToken = default);
    Task<bool> SubscribePageToWebhooksAsync(string pageId, string pageAccessToken, CancellationToken cancellationToken = default);
    Task<MetaSendResult> SendMessengerTextAsync(string pageAccessToken, string recipientExternalId, string text, CancellationToken cancellationToken = default, List<string>? quickReplies = null);
    Task<MetaSendResult> SendMessengerImageAsync(string pageAccessToken, string recipientExternalId, string imageUrl, CancellationToken cancellationToken = default);
    Task<MetaSendResult> SendMessengerCarouselAsync(string pageAccessToken, string recipientExternalId, List<MetaCarouselCard> cards, CancellationToken cancellationToken = default);
    Task<MetaSendResult> SendMessengerOrderReceiptAsync(string pageAccessToken, string recipientExternalId, MetaOrderReceipt receipt, CancellationToken cancellationToken = default);
    Task<string?> GetMessengerUserNameAsync(string pageAccessToken, string senderExternalId, CancellationToken cancellationToken = default);
    Task<MetaPublishResult> PublishPagePostAsync(string pageId, string pageAccessToken, string message, string? imageUrl, CancellationToken cancellationToken = default);
    string ResolvePublicAssetUrl(string assetUrl);
    bool ValidateWebhookSignature(string rawPayload, string? signatureHeader);
    bool ValidateVerifyToken(string? verifyToken);
    bool TryParseSignedRequest(string signedRequest, out string? userId);
}

public interface ISecretProtector
{
    string Encrypt(string plaintext);
    string Decrypt(string ciphertext);
    string CurrentKeyVersion { get; }
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string passwordHash);
}

public interface IJwtTokenService
{
    (string AccessToken, DateTimeOffset ExpiresAt) GenerateAccessToken(
        Guid userId,
        string email,
        string fullName,
        bool isPlatformSuperAdmin,
        Guid tenantId,
        string roleName,
        IEnumerable<string> permissions);

    string GenerateRefreshToken();
    string HashToken(string token);
}

public interface IRealtimeInboxNotifier
{
    Task NotifyMessageReceivedAsync(Guid tenantId, MessageDto message, ConversationListItemDto conversation, CancellationToken cancellationToken = default);
    Task NotifyMessageSentAsync(Guid tenantId, MessageDto message, ConversationListItemDto conversation, CancellationToken cancellationToken = default);
    Task NotifyConversationUpdatedAsync(Guid tenantId, ConversationListItemDto conversation, CancellationToken cancellationToken = default);
    Task NotifyAiStatusChangedAsync(Guid tenantId, Guid conversationId, string handlingMode, CancellationToken cancellationToken = default);
}
