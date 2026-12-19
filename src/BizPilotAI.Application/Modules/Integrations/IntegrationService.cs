using BizPilotAI.Application.Abstractions;
using BizPilotAI.Application.Modules.Billing;
using BizPilotAI.Contracts.Requests;
using BizPilotAI.Contracts.Responses;
using BizPilotAI.Domain.Constants;
using BizPilotAI.Domain.Entities;
using BizPilotAI.Domain.Enums;
using BizPilotAI.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace BizPilotAI.Application.Modules.Integrations;

public sealed class IntegrationService
{
    private readonly IApplicationDbContext _db;
    private readonly IMutableTenantContext _tenantContext;
    private readonly IMetaGraphClient _meta;
    private readonly ISecretProtector _secretProtector;
    private readonly SubscriptionGuard _subscriptionGuard;
    private readonly IMemoryCache _cache;

    private sealed record PendingMetaOAuthEntry(Guid TenantId, Guid UserId, List<MetaPageInfo> Pages);

    public IntegrationService(
        IApplicationDbContext db,
        IMutableTenantContext tenantContext,
        IMetaGraphClient meta,
        ISecretProtector secretProtector,
        SubscriptionGuard subscriptionGuard,
        IMemoryCache cache)
    {
        _db = db;
        _tenantContext = tenantContext;
        _meta = meta;
        _secretProtector = secretProtector;
        _subscriptionGuard = subscriptionGuard;
        _cache = cache;
    }

    public MetaConnectUrlResponse GetMetaOAuthUrl()
    {
        if (!_tenantContext.HasPermission(Permissions.IntegrationsManage))
            throw new ForbiddenException();

        var expiresUnix = DateTimeOffset.UtcNow.AddMinutes(15).ToUnixTimeSeconds();
        var rawState = $"{_tenantContext.TenantId:D}|{_tenantContext.UserId:D}|{expiresUnix}";
        var encrypted = _secretProtector.Encrypt(rawState);
        var state = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(encrypted))
            .Replace('+', '-').Replace('/', '_').TrimEnd('=');

        return new MetaConnectUrlResponse(_meta.BuildOAuthUrl(state), state);
    }

    public async Task<(int ConnectedCount, int TotalPagesFound, string? SelectionKey)> CompleteMetaOAuthCallbackAsync(
        string code,
        string state,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(state))
            throw new ValidationException("Missing OAuth code or state.");

        string decrypted;
        try
        {
            var padded = state.Replace('-', '+').Replace('_', '/');
            switch (padded.Length % 4)
            {
                case 2: padded += "=="; break;
                case 3: padded += "="; break;
            }
            var encrypted = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(padded));
            decrypted = _secretProtector.Decrypt(encrypted);
        }
        catch
        {
            throw new ForbiddenException("Invalid or tampered OAuth state.");
        }

        var parts = decrypted.Split('|');
        if (parts.Length != 3 ||
            !Guid.TryParse(parts[0], out var tenantId) ||
            !Guid.TryParse(parts[1], out var userId) ||
            !long.TryParse(parts[2], out var expiresUnix))
        {
            throw new ForbiddenException("Malformed OAuth state.");
        }

        if (DateTimeOffset.FromUnixTimeSeconds(expiresUnix) < DateTimeOffset.UtcNow)
            throw new ForbiddenException("OAuth session expired. Please try connecting again.");

        _tenantContext.EnableBypass();
        var isMember = await _db.TenantMembers.AnyAsync(
            m => m.TenantId == tenantId && m.UserId == userId && m.Status == TenantMemberStatus.Active, ct);
        if (!isMember)
            throw new ForbiddenException("Workspace membership is no longer active.");

        _tenantContext.SetContext(tenantId, userId, false, [Permissions.IntegrationsManage]);

        var pages = await _meta.ExchangeCodeAndGetPagesAsync(code, ct);
        if (pages.Count == 0)
            return (0, 0, null);

        // If the user only has 1 page, auto-connect immediately for 1-click UX
        if (pages.Count == 1)
        {
            await ConnectPageAsync(new ConnectMetaPageRequest(pages[0].PageId, pages[0].Name, pages[0].AccessToken, true), ct);
            return (1, 1, null);
        }

        // Multiple pages returned: let the user choose which page(s) to connect in QareebAI UI
        var selectionKey = Guid.NewGuid().ToString("N");
        _cache.Set($"meta_oauth_sel:{selectionKey}", new PendingMetaOAuthEntry(tenantId, userId, pages), TimeSpan.FromMinutes(10));
        return (0, pages.Count, selectionKey);
    }

    public async Task<MetaPendingSelectionResponse> GetPendingOAuthSelectionAsync(string selectionKey, CancellationToken ct = default)
    {
        if (!_tenantContext.HasPermission(Permissions.IntegrationsManage))
            throw new ForbiddenException();

        if (!_cache.TryGetValue($"meta_oauth_sel:{selectionKey}", out PendingMetaOAuthEntry? entry) ||
            entry is null ||
            entry.TenantId != _tenantContext.TenantId ||
            entry.UserId != _tenantContext.UserId)
        {
            throw new NotFoundException("OAuth selection session", selectionKey);
        }

        var sub = await _db.TenantSubscriptions.Include(s => s.SubscriptionPlan).FirstOrDefaultAsync(ct);
        var connectedIds = await _db.ConnectedChannels
            .Where(c => c.ConnectionStatus == ConnectionStatus.Connected && c.ChannelType == ChannelType.FacebookMessenger)
            .Select(c => c.ExternalAccountId)
            .ToListAsync(ct);

        var pageDtos = entry.Pages
            .Select(p => new MetaSelectablePageDto(p.PageId, p.Name, connectedIds.Contains(p.PageId)))
            .ToList();

        return new MetaPendingSelectionResponse(
            selectionKey,
            sub?.SubscriptionPlan.MaxChannels ?? 1,
            connectedIds.Count,
            pageDtos);
    }

    public async Task<List<ConnectedChannelDto>> CompleteSelectedPagesAsync(CompleteMetaSelectionRequest request, CancellationToken ct = default)
    {
        if (!_tenantContext.HasPermission(Permissions.IntegrationsManage))
            throw new ForbiddenException();

        if (request.PageIds is null || request.PageIds.Count == 0)
            throw new ValidationException("Please select at least one Facebook Page to connect.");

        if (!_cache.TryGetValue($"meta_oauth_sel:{request.SelectionKey}", out PendingMetaOAuthEntry? entry) ||
            entry is null ||
            entry.TenantId != _tenantContext.TenantId ||
            entry.UserId != _tenantContext.UserId)
        {
            throw new NotFoundException("OAuth selection session", request.SelectionKey);
        }

        var chosen = entry.Pages.Where(p => request.PageIds.Contains(p.PageId)).ToList();
        if (chosen.Count == 0)
            throw new ValidationException("Selected pages were not found in your OAuth session.");

        var results = new List<ConnectedChannelDto>();
        foreach (var page in chosen)
        {
            var dto = await ConnectPageAsync(new ConnectMetaPageRequest(page.PageId, page.Name, page.AccessToken, true), ct);
            results.Add(dto);
        }

        _cache.Remove($"meta_oauth_sel:{request.SelectionKey}");
        return results;
    }

    public async Task<List<ConnectedChannelDto>> GetChannelsAsync(CancellationToken ct = default)
    {
        var channels = await _db.ConnectedChannels
            .OrderByDescending(c => c.ConnectedAt)
            .ToListAsync(ct);

        return channels.Select(ToDto).ToList();
    }

    public async Task<ConnectedChannelDto> ConnectPageAsync(ConnectMetaPageRequest request, CancellationToken ct = default)
    {
        if (!_tenantContext.HasPermission(Permissions.IntegrationsManage))
            throw new ForbiddenException();

        var sub = await _subscriptionGuard.EnsureActiveSubscriptionAsync(ct: ct);

        var pageId = request.ExternalPageId.Trim();
        var usedByOtherTenant = await _db.ConnectedChannels
            .IgnoreQueryFilters()
            .AnyAsync(c => c.ExternalAccountId == pageId &&
                           c.ChannelType == ChannelType.FacebookMessenger &&
                           c.TenantId != _tenantContext.TenantId, ct);
        if (usedByOtherTenant)
            throw new ConflictException($"Facebook Page '{request.PageName}' ({pageId}) is already connected to another workspace.");

        var existing = await _db.ConnectedChannels
            .Include(c => c.Credential)
            .FirstOrDefaultAsync(c => c.ExternalAccountId == pageId && c.ChannelType == ChannelType.FacebookMessenger, ct);

        if (existing is null || existing.ConnectionStatus != ConnectionStatus.Connected)
        {
            var activeCount = await _db.ConnectedChannels.CountAsync(c => c.ConnectionStatus == ConnectionStatus.Connected, ct);
            if (sub is not null && activeCount >= sub.SubscriptionPlan.MaxChannels)
                throw new ValidationException($"Your {sub.SubscriptionPlan.Name} plan supports up to {sub.SubscriptionPlan.MaxChannels} connected Facebook Page(s).");
        }

        var subscribed = request.SubscribeWebhook
            && await _meta.SubscribePageToWebhooksAsync(request.ExternalPageId, request.AccessToken, ct);

        if (existing is not null)
        {
            existing.AccountName = request.PageName.Trim();
            existing.ConnectionStatus = ConnectionStatus.Connected;
            existing.WebhookSubscribed = subscribed;
            existing.DisconnectedAt = null;
            if (existing.Credential is not null)
            {
                existing.Credential.EncryptedAccessToken = _secretProtector.Encrypt(request.AccessToken);
                existing.Credential.EncryptionKeyVersion = _secretProtector.CurrentKeyVersion;
                existing.Credential.UpdatedAt = DateTimeOffset.UtcNow;
            }
            else
            {
                _db.ChannelCredentials.Add(new ChannelCredential
                {
                    ConnectedChannelId = existing.Id,
                    EncryptedAccessToken = _secretProtector.Encrypt(request.AccessToken),
                    EncryptionKeyVersion = _secretProtector.CurrentKeyVersion
                });
            }
            await _db.SaveChangesAsync(ct);
            return ToDto(existing);
        }

        var channel = new ConnectedChannel
        {
            TenantId = _tenantContext.TenantId,
            ChannelType = ChannelType.FacebookMessenger,
            ExternalAccountId = request.ExternalPageId.Trim(),
            AccountName = request.PageName.Trim(),
            ConnectionStatus = ConnectionStatus.Connected,
            WebhookSubscribed = subscribed
        };
        _db.ConnectedChannels.Add(channel);
        _db.ChannelCredentials.Add(new ChannelCredential
        {
            ConnectedChannelId = channel.Id,
            EncryptedAccessToken = _secretProtector.Encrypt(request.AccessToken),
            EncryptionKeyVersion = _secretProtector.CurrentKeyVersion
        });

        await _db.SaveChangesAsync(ct);
        return ToDto(channel);
    }

    public async Task DisconnectChannelAsync(Guid channelId, CancellationToken ct = default)
    {
        if (!_tenantContext.HasPermission(Permissions.IntegrationsManage))
            throw new ForbiddenException();

        var channel = await _db.ConnectedChannels.FirstOrDefaultAsync(c => c.Id == channelId, ct)
            ?? throw new NotFoundException(nameof(ConnectedChannel), channelId);

        channel.ConnectionStatus = ConnectionStatus.Disconnected;
        channel.WebhookSubscribed = false;
        channel.DisconnectedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<ConnectedChannelDto> ReconnectChannelAsync(Guid channelId, string newAccessToken, CancellationToken ct = default)
    {
        if (!_tenantContext.HasPermission(Permissions.IntegrationsManage))
            throw new ForbiddenException();

        var channel = await _db.ConnectedChannels.Include(c => c.Credential)
            .FirstOrDefaultAsync(c => c.Id == channelId, ct)
            ?? throw new NotFoundException(nameof(ConnectedChannel), channelId);

        var subscribed = await _meta.SubscribePageToWebhooksAsync(channel.ExternalAccountId, newAccessToken, ct);
        channel.ConnectionStatus = ConnectionStatus.Connected;
        channel.WebhookSubscribed = subscribed;
        channel.DisconnectedAt = null;

        if (channel.Credential is null)
        {
            _db.ChannelCredentials.Add(new ChannelCredential
            {
                ConnectedChannelId = channel.Id,
                EncryptedAccessToken = _secretProtector.Encrypt(newAccessToken),
                EncryptionKeyVersion = _secretProtector.CurrentKeyVersion
            });
        }
        else
        {
            channel.Credential.EncryptedAccessToken = _secretProtector.Encrypt(newAccessToken);
            channel.Credential.EncryptionKeyVersion = _secretProtector.CurrentKeyVersion;
            channel.Credential.UpdatedAt = DateTimeOffset.UtcNow;
        }

        await _db.SaveChangesAsync(ct);
        return ToDto(channel);
    }

    public async Task<(ConnectedChannel Channel, string DecryptedAccessToken)> GetChannelWithDecryptedTokenAsync(Guid channelId, CancellationToken ct = default)
    {
        var channel = await _db.ConnectedChannels
            .Include(c => c.Credential)
            .FirstOrDefaultAsync(c => c.Id == channelId, ct)
            ?? throw new NotFoundException(nameof(ConnectedChannel), channelId);

        if (channel.Credential is null || channel.ConnectionStatus != ConnectionStatus.Connected)
            throw new DomainException("Connected channel credential is missing or disconnected.", "CHANNEL_DISCONNECTED");

        return (channel, _secretProtector.Decrypt(channel.Credential.EncryptedAccessToken));
    }

    private static ConnectedChannelDto ToDto(ConnectedChannel c) => new(
        c.Id, c.ChannelType.ToString(), c.ExternalAccountId, c.AccountName,
        c.ConnectionStatus.ToString(), c.WebhookSubscribed, c.ConnectedAt, c.DisconnectedAt);
}
