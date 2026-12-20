using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using BizPilotAI.Application.Abstractions;
using BizPilotAI.Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BizPilotAI.Infrastructure.AI;

public sealed class AzureOpenAiOptions
{
    public const string SectionName = "AzureOpenAI";
    public string Endpoint { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public string ChatDeployment { get; set; } = "gpt-5-mini";
    public string EmbeddingDeployment { get; set; } = "text-embedding-3-small";
    public string ApiVersion { get; set; } = "2025-01-01-preview";
    public bool UseMockWhenUnconfigured { get; set; } = true;
}

/// <summary>
/// Azure OpenAI provider configured for the deployed gpt-5-mini model (chat + tool calling + optional embeddings).
/// </summary>
public sealed class AzureOpenAiProvider : IAiProvider
{
    private readonly HttpClient _http;
    private readonly AzureOpenAiOptions _options;
    private readonly ILogger<AzureOpenAiProvider> _logger;

    private static readonly ConcurrentDictionary<string, (string DataUrl, DateTimeOffset ExpiresAt)> ImageCache = new();
    private static readonly HttpClient ImageFetchClient = new() { Timeout = TimeSpan.FromSeconds(8) };
    private const int MaxImageBytes = 5 * 1024 * 1024;

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public AzureOpenAiProvider(HttpClient http, IOptions<AzureOpenAiOptions> options, ILogger<AzureOpenAiProvider> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
    }

    public string ProviderName => IsConfigured ? "AzureOpenAI" : "AzureOpenAI-Simulator";
    public string ModelName => _options.ChatDeployment;

    private bool IsConfigured =>
        !string.IsNullOrWhiteSpace(_options.Endpoint) &&
        !string.IsNullOrWhiteSpace(_options.ApiKey) &&
        !_options.Endpoint.Contains("YOUR-RESOURCE-NAME", StringComparison.OrdinalIgnoreCase) &&
        !_options.ApiKey.Contains("YOUR_AZURE_OPENAI_API_KEY", StringComparison.OrdinalIgnoreCase);

    public async Task<AiCompletionResult> GenerateAsync(AiCompletionRequest request, CancellationToken ct = default)
    {
        if (!IsConfigured)
        {
            if (!_options.UseMockWhenUnconfigured)
                throw new InvalidOperationException("Azure OpenAI Endpoint and ApiKey must be configured.");

            return SimulateGpt5MiniResponse(request);
        }

        var endpoint = _options.Endpoint.TrimEnd('/');
        var isV1Api = endpoint.EndsWith("/openai/v1", StringComparison.OrdinalIgnoreCase);
        var url = isV1Api
            ? $"{endpoint}/chat/completions"
            : $"{endpoint}/openai/deployments/{Uri.EscapeDataString(_options.ChatDeployment)}/chat/completions?api-version={Uri.EscapeDataString(_options.ApiVersion)}";

        var messagesPayload = new List<Dictionary<string, object?>>(request.Messages.Count);
        foreach (var m in request.Messages)
        {
            var dict = new Dictionary<string, object?> { ["role"] = m.Role };
            if (m.Role == "user" && !string.IsNullOrWhiteSpace(m.ImageUrl))
            {
                var visionUrl = await ResolveImageUrlForVisionAsync(m.ImageUrl, ct);
                if (!string.IsNullOrWhiteSpace(visionUrl))
                {
                    dict["content"] = new object[]
                    {
                        new { type = "text", text = string.IsNullOrWhiteSpace(m.Content) ? "Please identify this product." : m.Content },
                        new { type = "image_url", image_url = new { url = visionUrl, detail = "auto" } }
                    };
                }
                else if (m.Content is not null)
                {
                    dict["content"] = m.Content;
                }
            }
            else if (m.Content is not null)
            {
                dict["content"] = m.Content;
            }

            if (m.ToolCallId is not null) dict["tool_call_id"] = m.ToolCallId;
            if (m.Name is not null) dict["name"] = m.Name;
            if (m.ToolCalls is { Count: > 0 })
            {
                dict["tool_calls"] = m.ToolCalls.Select(tc => new
                {
                    id = tc.Id,
                    type = "function",
                    function = new { name = tc.Name, arguments = tc.ArgumentsJson }
                }).ToList();
            }
            messagesPayload.Add(dict);
        }

        var isReasoning = IsReasoningFamily(_options.ChatDeployment);
        var body = new Dictionary<string, object?>
        {
            ["messages"] = messagesPayload,
            ["max_completion_tokens"] = isReasoning ? Math.Max(request.MaxCompletionTokens, 2048) : request.MaxCompletionTokens
        };

        if (isV1Api)
        {
            body["model"] = _options.ChatDeployment;
        }

        // Note: gpt-5-mini and o-series reasoning models on Azure OpenAI require max_completion_tokens,
        // omit custom temperature values, and benefit from low reasoning_effort for low-latency chat.
        if (isReasoning)
        {
            body["reasoning_effort"] = "low";
        }
        else
        {
            body["temperature"] = 0.4;
        }

        if (request.JsonMode)
        {
            body["response_format"] = new { type = "json_object" };
        }

        if (request.Tools is { Count: > 0 })
        {
            body["tools"] = request.Tools.Select(t => new
            {
                type = "function",
                function = new
                {
                    name = t.Name,
                    description = t.Description,
                    parameters = JsonSerializer.Deserialize<JsonElement>(t.ParametersJsonSchema)
                }
            }).ToList();
            body["tool_choice"] = "auto";
        }

        using var httpReq = new HttpRequestMessage(HttpMethod.Post, url);
        httpReq.Headers.Add("api-key", _options.ApiKey);
        httpReq.Content = new StringContent(JsonSerializer.Serialize(body, JsonOpts), Encoding.UTF8, "application/json");

        using var response = await _http.SendAsync(httpReq, ct);
        var raw = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Azure OpenAI ({Deployment}) error {Status}: {Body}", _options.ChatDeployment, (int)response.StatusCode, raw);
            var detail = ExtractAzureErrorMessage(raw);
            throw new DomainException($"Azure OpenAI error ({(int)response.StatusCode}): {detail}", "AI_PROVIDER_ERROR");
        }

        using var doc = JsonDocument.Parse(raw);
        var root = doc.RootElement;
        var choice = root.GetProperty("choices")[0];
        var message = choice.GetProperty("message");
        var finishReason = choice.TryGetProperty("finish_reason", out var fr) ? fr.GetString() ?? "stop" : "stop";

        var content = message.TryGetProperty("content", out var contentProp) && contentProp.ValueKind == JsonValueKind.String
            ? contentProp.GetString()
            : null;

        var toolCalls = new List<AiToolCall>();
        if (message.TryGetProperty("tool_calls", out var tcArray) && tcArray.ValueKind == JsonValueKind.Array)
        {
            foreach (var tc in tcArray.EnumerateArray())
            {
                var fn = tc.GetProperty("function");
                toolCalls.Add(new AiToolCall(
                    tc.GetProperty("id").GetString() ?? Guid.NewGuid().ToString("N"),
                    fn.GetProperty("name").GetString() ?? "",
                    fn.GetProperty("arguments").GetString() ?? "{}"));
            }
        }

        var inputTokens = 0;
        var outputTokens = 0;
        if (root.TryGetProperty("usage", out var usage))
        {
            inputTokens = usage.TryGetProperty("prompt_tokens", out var pt) ? pt.GetInt32() : 0;
            outputTokens = usage.TryGetProperty("completion_tokens", out var ctProp) ? ctProp.GetInt32() : 0;
        }

        // Approximate gpt-5-mini pricing ($0.25 / 1M input, $2.00 / 1M output)
        var estimatedCost = (inputTokens * 0.00000025m) + (outputTokens * 0.00000200m);

        return new AiCompletionResult(
            content,
            toolCalls,
            finishReason,
            "AzureOpenAI",
            _options.ChatDeployment,
            inputTokens,
            outputTokens,
            estimatedCost);
    }

    public async Task<float[]?> CreateEmbeddingAsync(string text, CancellationToken ct = default)
    {
        if (!IsConfigured || string.IsNullOrWhiteSpace(_options.EmbeddingDeployment))
            return null;

        try
        {
            var endpoint = _options.Endpoint.TrimEnd('/');
            var isV1Api = endpoint.EndsWith("/openai/v1", StringComparison.OrdinalIgnoreCase);
            var url = isV1Api
                ? $"{endpoint}/embeddings"
                : $"{endpoint}/openai/deployments/{Uri.EscapeDataString(_options.EmbeddingDeployment)}/embeddings?api-version={Uri.EscapeDataString(_options.ApiVersion)}";

            using var httpReq = new HttpRequestMessage(HttpMethod.Post, url);
            httpReq.Headers.Add("api-key", _options.ApiKey);
            httpReq.Content = isV1Api
                ? JsonContent.Create(new { model = _options.EmbeddingDeployment, input = text })
                : JsonContent.Create(new { input = text });

            using var response = await _http.SendAsync(httpReq, ct);
            if (!response.IsSuccessStatusCode) return null;

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            var emb = doc.RootElement.GetProperty("data")[0].GetProperty("embedding");
            return emb.EnumerateArray().Select(e => e.GetSingle()).ToArray();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Embedding generation skipped; falling back to keyword retrieval.");
            return null;
        }
    }

    private static string ExtractAzureErrorMessage(string raw)
    {
        try
        {
            using var doc = JsonDocument.Parse(raw);
            if (doc.RootElement.TryGetProperty("error", out var err) &&
                err.TryGetProperty("message", out var msg) &&
                msg.ValueKind == JsonValueKind.String)
            {
                return msg.GetString()!;
            }
        }
        catch { /* fall back */ }
        return string.IsNullOrWhiteSpace(raw) ? "Empty error response from Azure OpenAI." : raw[..Math.Min(raw.Length, 300)];
    }

    private static bool IsReasoningFamily(string deployment) =>
        deployment.StartsWith("gpt-5", StringComparison.OrdinalIgnoreCase) ||
        deployment.StartsWith("o1", StringComparison.OrdinalIgnoreCase) ||
        deployment.StartsWith("o3", StringComparison.OrdinalIgnoreCase) ||
        deployment.StartsWith("o4", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Local development simulator when Azure OpenAI credentials are not yet set.
    /// Demonstrates real tool-calling against live PostgreSQL catalog/inventory/orders.
    /// </summary>
    private AiCompletionResult SimulateGpt5MiniResponse(AiCompletionRequest request)
    {
        if (request.JsonMode)
        {
            var userPrompt = request.Messages.LastOrDefault(m => m.Role == "user")?.Content ?? "Special Offer";
            var json = JsonSerializer.Serialize(new
            {
                title = "AI Campaign Draft — " + (userPrompt.Length > 40 ? userPrompt[..40] : userPrompt),
                headline = "নতুন কালেকশন এখন স্টকে! সীমিত সময়ের বিশেষ অফার!",
                bangla_caption = $"আমাদের নতুন কালেকশন নিয়ে চলে এলাম আপনার পছন্দের স্টাইলে! সেরা মানের প্রোডাক্ট, দ্রুত হোম ডেলিভারি (ঢাকায় ৳৭০, ঢাকার বাইরে ৳১৩০) এবং ক্যাশ অন ডেলিভারি সুবিধা। আজই অর্ডার করতে ইনবক্স করুন!",
                english_caption = $"Elevate your everyday style with our latest collection! Premium quality, nationwide Cash on Delivery across Bangladesh, and fast dispatch. Message us now to order your size!",
                hashtags = new[] { "#BizPilotAI", "#BangladeshFCommerce", "#OnlineShoppingBD", "#CashOnDelivery" },
                call_to_action = "অর্ডার করতে এখনই ইনবক্স করুন অথবা কমেন্টে 'Order' লিখুন!",
                image_prompt = "Clean modern e-commerce studio photography in warm natural Dhaka lighting, crisp product showcase banner, subtle emerald and amber brand accents"
            });
            return new AiCompletionResult(json, [], "stop", ProviderName, ModelName, 180, 140, 0.0003m);
        }

        // Check if we already got tool outputs in this turn
        var lastToolMsg = request.Messages.LastOrDefault(m => m.Role == "tool");
        var lastUserMsg = request.Messages.LastOrDefault(m => m.Role == "user")?.Content ?? "";
        var lower = lastUserMsg.ToLowerInvariant();

        if (lastToolMsg is null && request.Tools is { Count: > 0 })
        {
            // Trigger live tool lookup for product/price/stock/order queries
            if (lower.Contains("order") && (lower.Contains("bp-") || lower.Contains("status") || lower.Contains("track")))
            {
                var orderToken = lastUserMsg.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                    .FirstOrDefault(w => w.StartsWith("BP-", StringComparison.OrdinalIgnoreCase)) ?? "BP-2026-0001";
                return new AiCompletionResult(
                    null,
                    [new AiToolCall("call_order_1", "get_order_status", JsonSerializer.Serialize(new { order_number = orderToken }))],
                    "tool_calls", ProviderName, ModelName, 120, 30, 0.0001m);
            }

            if (lower.Contains("dispute") || lower.Contains("refund") || lower.Contains("complain") || lower.Contains("human") || lower.Contains("agent"))
            {
                return new AiCompletionResult(
                    null,
                    [new AiToolCall("call_handoff_1", "assign_human_agent", JsonSerializer.Serialize(new { reason = "Customer requested human support or raised a sensitive issue." }))],
                    "tool_calls", ProviderName, ModelName, 120, 30, 0.0001m);
            }

            if (lower.Contains("shirt") || lower.Contains("hoodie") || lower.Contains("panjabi") || lower.Contains("price") || lower.Contains("dam") || lower.Contains("দাম") || lower.Contains("ache") || lower.Contains("আছে") || lower.Contains("stock") || lower.Contains("product") || lower.Contains("black"))
            {
                var q = lower.Contains("shirt") || lower.Contains("black") ? "Black"
                    : lower.Contains("hoodie") ? "Hoodie"
                    : lower.Contains("panjabi") ? "Panjabi" : "";
                return new AiCompletionResult(
                    null,
                    [new AiToolCall("call_search_1", "search_products", JsonSerializer.Serialize(new { query = q }))],
                    "tool_calls", ProviderName, ModelName, 130, 32, 0.0001m);
            }
        }

        if (lastToolMsg is not null)
        {
            if (lastToolMsg.Name == "assign_human_agent")
            {
                return new AiCompletionResult(
                    "আমি আপনার মেসেজটি আমাদের একজন সাপোর্ট এজেন্টের কাছে ফরওয়ার্ড করেছি। খুব শীঘ্রই আমাদের টিম থেকে আপনাকে রিপ্লাই দেওয়া হবে। ধন্যবাদ!",
                    [], "stop", ProviderName, ModelName, 200, 55, 0.0002m);
            }

            if (lastToolMsg.Name == "search_products" && !string.IsNullOrWhiteSpace(lastToolMsg.Content))
            {
                try
                {
                    using var doc = JsonDocument.Parse(lastToolMsg.Content);
                    if (doc.RootElement.ValueKind == JsonValueKind.Array && doc.RootElement.GetArrayLength() > 0)
                    {
                        var first = doc.RootElement[0];
                        var name = first.GetProperty("name").GetString();
                        var price = first.TryGetProperty("effectivePrice", out var ep) ? ep.GetDecimal() : first.GetProperty("price").GetDecimal();
                        var stock = first.GetProperty("totalStock").GetInt32();
                        var sizes = first.TryGetProperty("availableSizes", out var sz)
                            ? string.Join(", ", sz.EnumerateArray().Select(s => s.GetString()))
                            : "Standard";

                        var reply = stock > 0
                            ? $"জি, আমাদের {name} available আছে। দাম ৳{price:N0} (স্টকে আছে {stock}টি, সাইজ: {sizes})। আপনার কোন size প্রয়োজন? অর্ডার করতে চাইলে আপনার নাম, ফোন নম্বর ও ঠিকানা জানাতে পারেন!"
                            : $"দুঃখিত, {name} এই মুহূর্তে স্টকে নেই। নতুন স্টক এলে আপনাকে জানাতে পারি!";
                        return new AiCompletionResult(reply, [], "stop", ProviderName, ModelName, 240, 70, 0.0002m);
                    }
                }
                catch { /* fall through */ }
            }

            return new AiCompletionResult(
                $"আমাদের সিস্টেম থেকে প্রাপ্ত তথ্য: {lastToolMsg.Content}\nআরও কোনো সাহায্য প্রয়োজন হলে জানাবেন!",
                [], "stop", ProviderName, ModelName, 210, 50, 0.0002m);
        }

        return new AiCompletionResult(
            "আসসালামু আলাইকুম! আমাদের পেজে স্বাগতম। আমি আপনাকে প্রোডাক্টের দাম, স্টক, ডেলিভারি চার্জ (ঢাকায় ৳৭০, ঢাকার বাইরে ৳১৩০) বা অর্ডার স্ট্যাটাস জানতে সাহায্য করতে পারি। কোন প্রোডাক্টটি খুঁজছেন?",
            [], "stop", ProviderName, ModelName, 140, 60, 0.0002m);
    }

    private async Task<string?> ResolveImageUrlForVisionAsync(string imageUrl, CancellationToken ct)
    {
        if (imageUrl.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase))
            return imageUrl;

        if (!Uri.TryCreate(imageUrl, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
            return null;

        var now = DateTimeOffset.UtcNow;
        if (ImageCache.TryGetValue(imageUrl, out var cached) && cached.ExpiresAt > now)
            return cached.DataUrl;

        try
        {
            using var resp = await ImageFetchClient.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!resp.IsSuccessStatusCode)
            {
                _logger.LogWarning("Could not download customer image ({Status}) for Vision: {Host}", resp.StatusCode, uri.Host);
                return uri.Scheme == Uri.UriSchemeHttps ? imageUrl : null;
            }

            if (resp.Content.Headers.ContentLength is > MaxImageBytes)
            {
                _logger.LogWarning("Customer image exceeds {MaxBytes} bytes limit, skipping Vision.", MaxImageBytes);
                return null;
            }

            var bytes = await resp.Content.ReadAsByteArrayAsync(ct);
            if (bytes.Length == 0 || bytes.Length > MaxImageBytes)
                return null;

            var mediaType = resp.Content.Headers.ContentType?.MediaType;
            if (string.IsNullOrWhiteSpace(mediaType) || !mediaType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
                mediaType = "image/jpeg";

            var dataUrl = $"data:{mediaType};base64,{Convert.ToBase64String(bytes)}";

            if (ImageCache.Count > 100)
            {
                foreach (var kv in ImageCache)
                {
                    if (kv.Value.ExpiresAt <= now)
                        ImageCache.TryRemove(kv.Key, out _);
                }
            }

            ImageCache[imageUrl] = (dataUrl, now.AddMinutes(5));
            return dataUrl;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed downloading customer image for Vision from {Host}", uri.Host);
            return uri.Scheme == Uri.UriSchemeHttps ? imageUrl : null;
        }
    }
}
