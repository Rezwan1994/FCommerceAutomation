using BizPilotAI.Application.Abstractions;
using BizPilotAI.Application.Modules.Billing;
using BizPilotAI.Contracts.Requests;
using BizPilotAI.Contracts.Responses;
using BizPilotAI.Domain.Constants;
using BizPilotAI.Domain.Entities;
using BizPilotAI.Domain.Enums;
using BizPilotAI.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace BizPilotAI.Application.Modules.Integrations;

public sealed class IntegrationService
{
    private readonly IApplicationDbContext _db;
    private readonly IMutableTenantContext _tenantContext;
    private readonly IMetaGraphClient _meta;
    private readonly ISecretProtector _secretProtector;
    private readonly SubscriptionGuard _subscriptionGuard;

    public IntegrationService(
        IApplicationDbContext db,
        IMutableTenantContext tenantContext,
        IMetaGraphClient meta,
        ISecretProtector secretProtector,
        SubscriptionGuard subscriptionGuard)
    {
        _db = db;
        _tenantContext = tenantContext;
        _meta = meta;
        _secretProtector = secretProtector;
        _subscriptionGuard = subscriptionGuard;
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

    public async Task<(int ConnectedCount, int TotalPagesFound)> CompleteMetaOAuthCallbackAsync(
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
        var connected = 0;

        foreach (var page in pages)
        {
            try
            {
                await ConnectPageAsync(new ConnectMetaPageRequest(page.PageId, page.Name, page.AccessToken, true), ct);
                connected++;
            }
            catch (ValidationException)
            {
                // Reached plan's MaxChannels limit; stop adding more pages cleanly
                break;
            }
            catch (ConflictException)
            {
                // Page already connected to another workspace; skip and continue with remaining pages
                continue;
            }
        }

        return (connected, pages.Count);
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
