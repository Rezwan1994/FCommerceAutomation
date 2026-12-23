using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BizPilotAI.Application.Abstractions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BizPilotAI.Infrastructure.Integrations;

public sealed class MetaOptions
{
    public const string SectionName = "Meta";
    public string AppId { get; set; } = string.Empty;
    public string AppSecret { get; set; } = string.Empty;
    public string WebhookVerifyToken { get; set; } = "bizpilot_meta_verify_token_change_me";
    public string GraphApiVersion { get; set; } = "v22.0";
    public string OAuthRedirectUri { get; set; } = "http://localhost:5080/api/v1/integrations/meta/callback";
    public string OAuthScopes { get; set; } = "pages_show_list,pages_messaging,pages_manage_metadata,pages_read_engagement";
}

public sealed class MetaGraphClient : IMetaGraphClient
{
    private readonly HttpClient _http;
    private readonly MetaOptions _options;
    private readonly ILogger<MetaGraphClient> _logger;

    public MetaGraphClient(HttpClient http, IOptions<MetaOptions> options, ILogger<MetaGraphClient> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
    }

    public string BuildOAuthUrl(string state)
    {
        var scopes = _options.OAuthScopes;
        return $"https://www.facebook.com/{_options.GraphApiVersion}/dialog/oauth" +
               $"?client_id={Uri.EscapeDataString(_options.AppId)}" +
               $"&redirect_uri={Uri.EscapeDataString(_options.OAuthRedirectUri)}" +
               $"&state={Uri.EscapeDataString(state)}" +
               $"&scope={Uri.EscapeDataString(scopes)}";
    }

    public async Task<List<MetaPageInfo>> ExchangeCodeAndGetPagesAsync(string code, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(_options.AppId) || string.IsNullOrWhiteSpace(_options.AppSecret))
        {
            _logger.LogWarning("Meta AppId/AppSecret not configured; returning empty OAuth page list.");
            return new List<MetaPageInfo>();
        }

        var tokenUrl = $"https://graph.facebook.com/{_options.GraphApiVersion}/oauth/access_token" +
                       $"?client_id={Uri.EscapeDataString(_options.AppId)}" +
                       $"&redirect_uri={Uri.EscapeDataString(_options.OAuthRedirectUri)}" +
                       $"&client_secret={Uri.EscapeDataString(_options.AppSecret)}" +
                       $"&code={Uri.EscapeDataString(code)}";

        var tokenRes = await _http.GetFromJsonAsync<JsonElement>(tokenUrl, ct);
        if (!tokenRes.TryGetProperty("access_token", out var userTokenElem))
            return new List<MetaPageInfo>();

        var userToken = userTokenElem.GetString()!;
        var accountsUrl = $"https://graph.facebook.com/{_options.GraphApiVersion}/me/accounts?fields=id,name,access_token&access_token={Uri.EscapeDataString(userToken)}";
        var accountsRes = await _http.GetFromJsonAsync<JsonElement>(accountsUrl, ct);

        var pages = new List<MetaPageInfo>();
        if (accountsRes.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in data.EnumerateArray())
            {
                pages.Add(new MetaPageInfo(
                    item.GetProperty("id").GetString()!,
                    item.GetProperty("name").GetString()!,
                    item.GetProperty("access_token").GetString()!));
            }
        }
        return pages;
    }

    public async Task<bool> SubscribePageToWebhooksAsync(string pageId, string pageAccessToken, CancellationToken ct = default)
    {
        if (pageAccessToken.StartsWith("DEMO_", StringComparison.OrdinalIgnoreCase))
            return true;

        var url = $"https://graph.facebook.com/{_options.GraphApiVersion}/{Uri.EscapeDataString(pageId)}/subscribed_apps" +
                  $"?subscribed_fields=messages,messaging_postbacks,message_deliveries,message_reads&access_token={Uri.EscapeDataString(pageAccessToken)}";

        using var response = await _http.PostAsync(url, null, ct);
        return response.IsSuccessStatusCode;
    }

    public async Task<MetaSendResult> SendMessengerTextAsync(string pageAccessToken, string recipientExternalId, string text, CancellationToken ct = default, List<string>? quickReplies = null)
    {
        if (pageAccessToken.StartsWith("DEMO_", StringComparison.OrdinalIgnoreCase))
        {
            return new MetaSendResult(true, $"demo_mid_{Guid.NewGuid():N}", null);
        }

        var url = $"https://graph.facebook.com/{_options.GraphApiVersion}/me/messages?access_token={Uri.EscapeDataString(pageAccessToken)}";
        object messageObj = quickReplies is { Count: > 0 }
            ? new
            {
                text,
                quick_replies = quickReplies.Take(13).Select(q => new
                {
                    content_type = "text",
                    title = q.Length > 20 ? q[..20] : q,
                    payload = q
                }).ToList()
            }
            : new { text };

        var payload = new
        {
            messaging_type = "RESPONSE",
            recipient = new { id = recipientExternalId },
            message = messageObj
        };

        using var response = await _http.PostAsJsonAsync(url, payload, ct);
        var body = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("Meta Send API failed ({Status}): {Body}", (int)response.StatusCode, body);
            return new MetaSendResult(false, null, $"Meta API returned {(int)response.StatusCode}");
        }

        try
        {
            using var doc = JsonDocument.Parse(body);
            var mid = doc.RootElement.TryGetProperty("message_id", out var midProp) ? midProp.GetString() : null;
            return new MetaSendResult(true, mid, null);
        }
        catch
        {
            return new MetaSendResult(true, null, null);
        }
    }

    public async Task<MetaSendResult> SendMessengerCarouselAsync(string pageAccessToken, string recipientExternalId, List<MetaCarouselCard> cards, CancellationToken ct = default)
    {
        if (cards.Count == 0)
            return new MetaSendResult(true, null, null);

        if (pageAccessToken.StartsWith("DEMO_", StringComparison.OrdinalIgnoreCase))
            return new MetaSendResult(true, $"demo_carousel_{Guid.NewGuid():N}", null);

        var url = $"https://graph.facebook.com/{_options.GraphApiVersion}/me/messages?access_token={Uri.EscapeDataString(pageAccessToken)}";
        var elements = cards.Take(10).Select(c => new
        {
            title = c.Title.Length > 80 ? c.Title[..80] : c.Title,
            subtitle = c.Subtitle is { Length: > 80 } ? c.Subtitle[..80] : c.Subtitle,
            image_url = c.ImageUrl,
            buttons = new[]
            {
                new { type = "postback", title = "Order Now", payload = $"ORDER:{c.Title}" }
            }
        }).ToList();

        var payload = new
        {
            messaging_type = "RESPONSE",
            recipient = new { id = recipientExternalId },
            message = new
            {
                attachment = new
                {
                    type = "template",
                    payload = new
                    {
                        template_type = "generic",
                        elements
                    }
                }
            }
        };

        using var response = await _http.PostAsJsonAsync(url, payload, ct);
        var body = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("Meta Carousel API failed ({Status}): {Body}", (int)response.StatusCode, body);
            return new MetaSendResult(false, null, $"Meta Carousel API returned {(int)response.StatusCode}");
        }

        try
        {
            using var doc = JsonDocument.Parse(body);
            var mid = doc.RootElement.TryGetProperty("message_id", out var midProp) ? midProp.GetString() : null;
            return new MetaSendResult(true, mid, null);
        }
        catch
        {
            return new MetaSendResult(true, null, null);
        }
    }

    public async Task<MetaSendResult> SendMessengerOrderReceiptAsync(string pageAccessToken, string recipientExternalId, MetaOrderReceipt receipt, CancellationToken ct = default)
    {
        if (pageAccessToken.StartsWith("DEMO_", StringComparison.OrdinalIgnoreCase))
            return new MetaSendResult(true, $"demo_receipt_{Guid.NewGuid():N}", null);

        var url = $"https://graph.facebook.com/{_options.GraphApiVersion}/me/messages?access_token={Uri.EscapeDataString(pageAccessToken)}";
        var element = new Dictionary<string, object?>
        {
            ["title"] = receipt.ProductName.Length > 80 ? receipt.ProductName[..80] : receipt.ProductName,
            ["subtitle"] = $"Order #{receipt.OrderNumber}",
            ["quantity"] = Math.Max(1, receipt.Quantity),
            ["price"] = receipt.UnitPrice,
            ["currency"] = "BDT"
        };
        if (!string.IsNullOrWhiteSpace(receipt.ProductImageUrl))
        {
            element["image_url"] = ResolvePublicAssetUrl(receipt.ProductImageUrl);
        }

        var payload = new
        {
            messaging_type = "RESPONSE",
            recipient = new { id = recipientExternalId },
            message = new
            {
                attachment = new
                {
                    type = "template",
                    payload = new
                    {
                        template_type = "receipt",
                        recipient_name = string.IsNullOrWhiteSpace(receipt.CustomerName) ? "Valued Customer" : receipt.CustomerName,
                        order_number = receipt.OrderNumber,
                        currency = "BDT",
                        payment_method = string.IsNullOrWhiteSpace(receipt.PaymentMethod) ? "Cash on Delivery" : receipt.PaymentMethod,
                        timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(),
                        address = new
                        {
                            street_1 = string.IsNullOrWhiteSpace(receipt.StreetAddress) ? "Bangladesh" : receipt.StreetAddress,
                            city = string.IsNullOrWhiteSpace(receipt.District) ? "Dhaka" : receipt.District,
                            postal_code = "1000",
                            state = string.IsNullOrWhiteSpace(receipt.District) ? "Dhaka" : receipt.District,
                            country = "BD"
                        },
                        summary = new
                        {
                            subtotal = receipt.SubTotal,
                            shipping_cost = receipt.DeliveryCharge,
                            total_cost = receipt.TotalAmount
                        },
                        elements = new[] { element }
                    }
                }
            }
        };

        using var response = await _http.PostAsJsonAsync(url, payload, ct);
        var body = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("Meta Receipt API failed ({Status}): {Body}", (int)response.StatusCode, body);
            return new MetaSendResult(false, null, $"Meta Receipt API returned {(int)response.StatusCode}");
        }

        try
        {
            using var doc = JsonDocument.Parse(body);
            var mid = doc.RootElement.TryGetProperty("message_id", out var midProp) ? midProp.GetString() : null;
            return new MetaSendResult(true, mid, null);
        }
        catch
        {
            return new MetaSendResult(true, null, null);
        }
    }

    public async Task<MetaSendResult> SendMessengerImageAsync(string pageAccessToken, string recipientExternalId, string imageUrl, CancellationToken ct = default)
    {
        if (pageAccessToken.StartsWith("DEMO_", StringComparison.OrdinalIgnoreCase))
        {
            return new MetaSendResult(true, $"demo_img_mid_{Guid.NewGuid():N}", null);
        }

        var url = $"https://graph.facebook.com/{_options.GraphApiVersion}/me/messages?access_token={Uri.EscapeDataString(pageAccessToken)}";
        var payload = new
        {
            messaging_type = "RESPONSE",
            recipient = new { id = recipientExternalId },
            message = new
            {
                attachment = new
                {
                    type = "image",
                    payload = new { url = imageUrl, is_reusable = true }
                }
            }
        };

        using var response = await _http.PostAsJsonAsync(url, payload, ct);
        var body = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("Meta Send Image API failed ({Status}): {Body}", (int)response.StatusCode, body);
            return new MetaSendResult(false, null, $"Meta Image API returned {(int)response.StatusCode}");
        }

        try
        {
            using var doc = JsonDocument.Parse(body);
            var mid = doc.RootElement.TryGetProperty("message_id", out var midProp) ? midProp.GetString() : null;
            return new MetaSendResult(true, mid, null);
        }
        catch
        {
            return new MetaSendResult(true, null, null);
        }
    }

    public async Task<MetaPublishResult> PublishPagePostAsync(string pageId, string pageAccessToken, string message, string? imageUrl, CancellationToken ct = default)
    {
        if (pageAccessToken.StartsWith("DEMO_", StringComparison.OrdinalIgnoreCase))
        {
            return new MetaPublishResult(true, $"demo_post_{Guid.NewGuid():N}", null);
        }

        string url;
        object payload;
        if (!string.IsNullOrWhiteSpace(imageUrl))
        {
            url = $"https://graph.facebook.com/{_options.GraphApiVersion}/{Uri.EscapeDataString(pageId)}/photos?access_token={Uri.EscapeDataString(pageAccessToken)}";
            payload = new { url = imageUrl, caption = message };
        }
        else
        {
            url = $"https://graph.facebook.com/{_options.GraphApiVersion}/{Uri.EscapeDataString(pageId)}/feed?access_token={Uri.EscapeDataString(pageAccessToken)}";
            payload = new { message };
        }

        using var response = await _http.PostAsJsonAsync(url, payload, ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("Meta Publish API failed ({Status}): {Body}", (int)response.StatusCode, body);
            return new MetaPublishResult(false, null, $"Meta Publish failed with status {(int)response.StatusCode}");
        }

        using var doc = JsonDocument.Parse(body);
        var postId = doc.RootElement.TryGetProperty("post_id", out var p1) ? p1.GetString()
            : doc.RootElement.TryGetProperty("id", out var p2) ? p2.GetString() : null;

        return new MetaPublishResult(true, postId, null);
    }

    public string ResolvePublicAssetUrl(string assetUrl)
    {
        if (string.IsNullOrWhiteSpace(assetUrl) ||
            assetUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            assetUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return assetUrl;
        }

        if (Uri.TryCreate(_options.OAuthRedirectUri, UriKind.Absolute, out var uri))
        {
            var baseUrl = $"{uri.Scheme}://{uri.Authority}";
            return $"{baseUrl}{(assetUrl.StartsWith('/') ? assetUrl : "/" + assetUrl)}";
        }

        return assetUrl;
    }

    public bool ValidateWebhookSignature(string rawPayload, string? signatureHeader)
    {
        if (string.IsNullOrWhiteSpace(_options.AppSecret))
            return true; // Only allow unsigned payloads in local unconfigured dev mode

        if (string.IsNullOrWhiteSpace(signatureHeader) || !signatureHeader.StartsWith("sha256=", StringComparison.OrdinalIgnoreCase))
            return false;

        var expectedHex = signatureHeader["sha256=".Length..];
        var keyBytes = Encoding.UTF8.GetBytes(_options.AppSecret);
        var payloadBytes = Encoding.UTF8.GetBytes(rawPayload);
        var computedHash = HMACSHA256.HashData(keyBytes, payloadBytes);
        var computedHex = Convert.ToHexString(computedHash).ToLowerInvariant();

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(computedHex),
            Encoding.UTF8.GetBytes(expectedHex.ToLowerInvariant()));
    }

    public bool ValidateVerifyToken(string? verifyToken)
    {
        if (string.IsNullOrWhiteSpace(verifyToken) || string.IsNullOrWhiteSpace(_options.WebhookVerifyToken))
            return false;

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(verifyToken),
            Encoding.UTF8.GetBytes(_options.WebhookVerifyToken));
    }

    public async Task<string?> GetMessengerUserNameAsync(string pageAccessToken, string senderExternalId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(pageAccessToken) ||
            string.IsNullOrWhiteSpace(senderExternalId) ||
            pageAccessToken.StartsWith("DEMO_", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        try
        {
            var url = $"https://graph.facebook.com/{_options.GraphApiVersion}/{Uri.EscapeDataString(senderExternalId)}" +
                      $"?fields=name,first_name,last_name&access_token={Uri.EscapeDataString(pageAccessToken)}";
            using var response = await _http.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogDebug("Meta User Profile lookup returned {Status} for {SenderId}", (int)response.StatusCode, senderExternalId);
                return null;
            }

            using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
            var root = doc.RootElement;

            if (root.TryGetProperty("name", out var nameProp) && nameProp.ValueKind == JsonValueKind.String)
            {
                var full = nameProp.GetString()?.Trim();
                if (!string.IsNullOrWhiteSpace(full)) return full;
            }

            var first = root.TryGetProperty("first_name", out var fp) && fp.ValueKind == JsonValueKind.String ? fp.GetString()?.Trim() : null;
            var last = root.TryGetProperty("last_name", out var lp) && lp.ValueKind == JsonValueKind.String ? lp.GetString()?.Trim() : null;
            var combined = string.Join(" ", new[] { first, last }.Where(s => !string.IsNullOrWhiteSpace(s)));
            return string.IsNullOrWhiteSpace(combined) ? null : combined;
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Failed resolving Meta user profile name for {SenderId}", senderExternalId);
            return null;
        }
    }

    public bool TryParseSignedRequest(string signedRequest, out string? userId)
    {
        userId = null;
        if (string.IsNullOrWhiteSpace(signedRequest))
            return false;

        var parts = signedRequest.Split('.', 2);
        if (parts.Length != 2)
            return false;

        try
        {
            var sigBytes = Base64UrlDecode(parts[0]);
            var payloadBytes = Base64UrlDecode(parts[1]);

            if (!string.IsNullOrWhiteSpace(_options.AppSecret))
            {
                using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_options.AppSecret));
                var expectedSig = hmac.ComputeHash(Encoding.UTF8.GetBytes(parts[1]));
                if (sigBytes.Length != expectedSig.Length || !CryptographicOperations.FixedTimeEquals(sigBytes, expectedSig))
                    return false;
            }

            using var doc = JsonDocument.Parse(payloadBytes);
            if (doc.RootElement.TryGetProperty("user_id", out var uidProp) && uidProp.ValueKind == JsonValueKind.String)
                userId = uidProp.GetString();

            return true;
        }
        catch
        {
            return false;
        }
    }

    private static byte[] Base64UrlDecode(string input)
    {
        var padded = input.Replace('-', '+').Replace('_', '/');
        switch (padded.Length % 4)
        {
            case 2: padded += "=="; break;
            case 3: padded += "="; break;
        }
        return Convert.FromBase64String(padded);
    }
}
