using System.Text.Json;
using BizPilotAI.Application.Abstractions;
using BizPilotAI.Application.Modules.Billing;
using BizPilotAI.Contracts.Requests;
using BizPilotAI.Contracts.Responses;
using BizPilotAI.Domain.Constants;
using BizPilotAI.Domain.Entities;
using BizPilotAI.Domain.Enums;
using BizPilotAI.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace BizPilotAI.Application.Modules.Marketing;

public sealed class MarketingService
{
    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IAiProvider _aiProvider;
    private readonly SubscriptionGuard _subscriptionGuard;

    public MarketingService(IApplicationDbContext db, ITenantContext tenantContext, IAiProvider aiProvider, SubscriptionGuard subscriptionGuard)
    {
        _db = db;
        _tenantContext = tenantContext;
        _aiProvider = aiProvider;
        _subscriptionGuard = subscriptionGuard;
    }

    public async Task<BrandProfileDto> GetBrandProfileAsync(CancellationToken ct = default)
    {
        var profile = await _db.BrandProfiles.FirstOrDefaultAsync(ct);
        if (profile is null)
        {
            var tenant = await _db.Tenants.FirstAsync(t => t.Id == _tenantContext.TenantId, ct);
            profile = new BrandProfile
            {
                TenantId = _tenantContext.TenantId,
                BusinessName = tenant.Name,
                Industry = tenant.BusinessType
            };
            _db.BrandProfiles.Add(profile);
            await _db.SaveChangesAsync(ct);
        }
        return ToBrandDto(profile);
    }

    public async Task<BrandProfileDto> UpsertBrandProfileAsync(UpsertBrandProfileRequest request, CancellationToken ct = default)
    {
        if (!_tenantContext.HasPermission(Permissions.MarketingCreate))
            throw new ForbiddenException();

        var profile = await _db.BrandProfiles.FirstOrDefaultAsync(ct);
        if (profile is null)
        {
            profile = new BrandProfile { TenantId = _tenantContext.TenantId };
            _db.BrandProfiles.Add(profile);
        }

        profile.BusinessName = request.BusinessName.Trim();
        profile.Industry = request.Industry.Trim();
        profile.Description = request.Description.Trim();
        profile.TargetAudience = request.TargetAudience.Trim();
        profile.BrandVoice = request.BrandVoice.Trim();
        profile.DefaultLanguage = request.DefaultLanguage.Trim();
        profile.BrandColorsJson = JsonSerializer.Serialize(request.BrandColors ?? []);
        profile.LogoUrl = request.LogoUrl;
        profile.ContentGuidelines = request.ContentGuidelines;

        await _db.SaveChangesAsync(ct);
        return ToBrandDto(profile);
    }

    public async Task<GeneratedMarketingContentDto> GenerateContentAsync(GenerateMarketingContentRequest request, CancellationToken ct = default)
    {
        if (!_tenantContext.HasPermission(Permissions.MarketingCreate))
            throw new ForbiddenException();

        await _subscriptionGuard.EnsureActiveSubscriptionAsync(requireMarketingStudio: true, ct: ct);

        var brand = await _db.BrandProfiles.FirstOrDefaultAsync(ct);
        Product? product = null;
        if (request.ProductId.HasValue)
        {
            product = await _db.Products.FirstOrDefaultAsync(p => p.Id == request.ProductId.Value, ct);
        }

        var brandContext = brand is not null
            ? $"Business: {brand.BusinessName} ({brand.Industry}). Brand Voice: {brand.BrandVoice}. Description: {brand.Description}. Guidelines: {brand.ContentGuidelines}."
            : "Bangladeshi F-commerce brand.";

        var productContext = product is not null
            ? $"Featured Product: {product.Name}, SKU: {product.Sku}, Price: ৳{(product.DiscountPrice ?? product.Price):N0} (Regular ৳{product.Price:N0}). Description: {product.Description}."
            : "";

        var systemPrompt = """
            You are an expert Bangladeshi F-commerce social media copywriter.
            Return ONLY valid JSON with these exact keys:
            {
              "title": "short campaign title",
              "headline": "attention-grabbing promotional headline",
              "bangla_caption": "engaging natural Bangla caption with BDT price if given",
              "english_caption": "engaging English caption",
              "hashtags": ["#Tag1", "#Tag2", "#Tag3", "#Tag4", "#Tag5"],
              "call_to_action": "clear Bangladeshi F-commerce CTA",
              "image_prompt": "detailed visual concept prompt for creative banner generation"
            }
            """;

        var userPrompt = $"{brandContext}\n{productContext}\nTopic: {request.Topic}\nObjective: {request.CampaignObjective}\nTarget Audience: {request.TargetAudience}\nLanguage Preference: {request.Language}\nTone: {request.Tone}\nPlatform: {request.Platform}";

        var completion = await _aiProvider.GenerateAsync(new AiCompletionRequest(
            [new("system", systemPrompt), new("user", userPrompt)],
            MaxCompletionTokens: 900,
            JsonMode: true), ct);

        _db.AiUsageLogs.Add(new AiUsageLog
        {
            TenantId = _tenantContext.TenantId,
            Provider = completion.Provider,
            Model = completion.Model,
            Operation = "marketing_generate",
            InputTokens = completion.InputTokens,
            OutputTokens = completion.OutputTokens,
            EstimatedCost = completion.EstimatedCostUsd
        });
        await _db.SaveChangesAsync(ct);

        string title = request.Topic, headline = request.Topic, bnCaption = "", enCaption = "", cta = "", imgPrompt = "";
        var hashtags = new List<string>();

        try
        {
            using var doc = JsonDocument.Parse(completion.Content ?? "{}");
            var root = doc.RootElement;
            title = GetStr(root, "title") ?? request.Topic;
            headline = GetStr(root, "headline") ?? request.Topic;
            bnCaption = GetStr(root, "bangla_caption") ?? "";
            enCaption = GetStr(root, "english_caption") ?? "";
            cta = GetStr(root, "call_to_action") ?? "";
            imgPrompt = GetStr(root, "image_prompt") ?? "";
            if (root.TryGetProperty("hashtags", out var hArr) && hArr.ValueKind == JsonValueKind.Array)
            {
                hashtags = hArr.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()!).ToList();
            }
        }
        catch
        {
            bnCaption = completion.Content ?? "";
        }

        return new GeneratedMarketingContentDto(
            title, headline, bnCaption, enCaption, hashtags, cta, imgPrompt,
            request.Platform, completion.Provider, completion.Model);
    }

    public async Task<List<ContentPostDto>> GetPostsAsync(string? status = null, CancellationToken ct = default)
    {
        var q = _db.ContentPosts
            .Include(p => p.ScheduledPosts)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<ContentStatus>(status, true, out var st))
            q = q.Where(p => p.Status == st);

        var posts = await q.OrderByDescending(p => p.CreatedAt).ToListAsync(ct);
        return posts.Select(ToPostDto).ToList();
    }

    public async Task<ContentPostDto> CreatePostAsync(CreateContentPostRequest request, CancellationToken ct = default)
    {
        if (!_tenantContext.HasPermission(Permissions.MarketingCreate))
            throw new ForbiddenException();

        var platform = Enum.TryParse<ContentPlatform>(request.Platform, true, out var pf) ? pf : ContentPlatform.Facebook;
        var post = new ContentPost
        {
            TenantId = _tenantContext.TenantId,
            CampaignId = request.CampaignId,
            ProductId = request.ProductId,
            Title = request.Title.Trim(),
            Headline = request.Headline?.Trim(),
            Caption = request.Caption.Trim(),
            CallToAction = request.CallToAction?.Trim(),
            HashtagsJson = JsonSerializer.Serialize(request.Hashtags ?? []),
            ImagePrompt = request.ImagePrompt,
            CreativeUrl = request.CreativeUrl,
            Platform = platform,
            Status = ContentStatus.Draft,
            CreatedBy = _tenantContext.UserId
        };
        _db.ContentPosts.Add(post);
        await _db.SaveChangesAsync(ct);
        return ToPostDto(post);
    }

    public async Task<ContentPostDto> UpdatePostAsync(Guid postId, UpdateContentPostRequest request, CancellationToken ct = default)
    {
        if (!_tenantContext.HasPermission(Permissions.MarketingCreate))
            throw new ForbiddenException();

        var post = await _db.ContentPosts.Include(p => p.ScheduledPosts).FirstOrDefaultAsync(p => p.Id == postId, ct)
            ?? throw new NotFoundException(nameof(ContentPost), postId);

        if (post.Status == ContentStatus.Published)
            throw new ValidationException("Published posts cannot be edited.");

        post.Title = request.Title.Trim();
        post.Headline = request.Headline?.Trim();
        post.Caption = request.Caption.Trim();
        post.CallToAction = request.CallToAction?.Trim();
        post.HashtagsJson = JsonSerializer.Serialize(request.Hashtags ?? []);
        post.ImagePrompt = request.ImagePrompt;
        post.CreativeUrl = request.CreativeUrl;
        if (Enum.TryParse<ContentPlatform>(request.Platform, true, out var pf))
            post.Platform = pf;

        await _db.SaveChangesAsync(ct);
        return ToPostDto(post);
    }

    public async Task<ContentPostDto> SubmitForApprovalAsync(Guid postId, CancellationToken ct = default)
    {
        if (!_tenantContext.HasPermission(Permissions.MarketingCreate))
            throw new ForbiddenException();

        var post = await _db.ContentPosts.Include(p => p.ScheduledPosts).FirstOrDefaultAsync(p => p.Id == postId, ct)
            ?? throw new NotFoundException(nameof(ContentPost), postId);

        post.Status = ContentStatus.PendingApproval;
        _db.ContentApprovals.Add(new ContentApproval
        {
            TenantId = _tenantContext.TenantId,
            ContentPostId = post.Id,
            RequestedBy = _tenantContext.UserId,
            Status = ApprovalStatus.Pending
        });

        await _db.SaveChangesAsync(ct);
        return ToPostDto(post);
    }

    public async Task<ContentPostDto> ApprovePostAsync(Guid postId, ApproveContentRequest request, CancellationToken ct = default)
    {
        if (!_tenantContext.HasPermission(Permissions.MarketingApprove))
            throw new ForbiddenException();

        var post = await _db.ContentPosts.Include(p => p.ScheduledPosts).FirstOrDefaultAsync(p => p.Id == postId, ct)
            ?? throw new NotFoundException(nameof(ContentPost), postId);

        post.Status = request.Approve ? ContentStatus.Approved : ContentStatus.Draft;

        var approval = await _db.ContentApprovals
            .Where(a => a.ContentPostId == post.Id && a.Status == ApprovalStatus.Pending)
            .OrderByDescending(a => a.CreatedAt)
            .FirstOrDefaultAsync(ct);

        if (approval is null)
        {
            approval = new ContentApproval
            {
                TenantId = _tenantContext.TenantId,
                ContentPostId = post.Id,
                RequestedBy = post.CreatedBy
            };
            _db.ContentApprovals.Add(approval);
        }

        approval.ApprovedBy = _tenantContext.UserId;
        approval.Status = request.Approve ? ApprovalStatus.Approved : ApprovalStatus.Rejected;
        approval.Comments = request.Comments;
        approval.ApprovedAt = DateTimeOffset.UtcNow;

        await _db.SaveChangesAsync(ct);
        return ToPostDto(post);
    }

    private static string? GetStr(JsonElement el, string prop) =>
        el.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static BrandProfileDto ToBrandDto(BrandProfile b)
    {
        List<string> colors;
        try { colors = JsonSerializer.Deserialize<List<string>>(b.BrandColorsJson) ?? []; }
        catch { colors = []; }

        return new BrandProfileDto(
            b.Id, b.BusinessName, b.Industry, b.Description, b.TargetAudience,
            b.BrandVoice, b.DefaultLanguage, colors, b.LogoUrl, b.ContentGuidelines);
    }

    public static ContentPostDto ToPostDto(ContentPost p)
    {
        List<string> tags;
        try { tags = JsonSerializer.Deserialize<List<string>>(p.HashtagsJson) ?? []; }
        catch { tags = []; }

        var latestSched = p.ScheduledPosts.OrderByDescending(s => s.CreatedAt).FirstOrDefault();

        return new ContentPostDto(
            p.Id, p.Title, p.Headline, p.Caption, p.CallToAction, tags,
            p.ImagePrompt, p.CreativeUrl, p.Platform.ToString(), p.Status.ToString(),
            latestSched?.ScheduledAt, latestSched?.PublishedAt, latestSched?.ExternalPostId,
            latestSched?.LastError, p.CreatedAt);
    }
}
