using BizPilotAI.Application.Abstractions;
using BizPilotAI.Application.Common;
using BizPilotAI.Contracts.Requests;
using BizPilotAI.Contracts.Responses;
using BizPilotAI.Domain.Constants;
using BizPilotAI.Domain.Entities;
using BizPilotAI.Domain.Enums;
using BizPilotAI.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace BizPilotAI.Application.Modules.CRM;

public sealed class LeadService
{
    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenantContext;

    public LeadService(IApplicationDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<List<LeadDto>> GetLeadsAsync(string? status = null, CancellationToken ct = default)
    {
        var q = _db.Leads
            .Include(l => l.Customer)
            .Include(l => l.InterestedProduct)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<LeadStatus>(status, true, out var parsed))
            q = q.Where(l => l.Status == parsed);

        var leads = await q.OrderByDescending(l => l.CreatedAt).ToListAsync(ct);
        return leads.Select(ToDto).ToList();
    }

    public async Task<LeadDto> CreateLeadAsync(CreateLeadRequest request, bool bypassPermissionCheck = false, CancellationToken ct = default)
    {
        if (!bypassPermissionCheck && !_tenantContext.HasPermission(Permissions.CrmManage))
            throw new ForbiddenException();

        Customer customer;
        if (request.CustomerId.HasValue)
        {
            customer = await _db.Customers.FirstOrDefaultAsync(c => c.Id == request.CustomerId.Value, ct)
                ?? throw new NotFoundException(nameof(Customer), request.CustomerId.Value);

            if (!string.IsNullOrWhiteSpace(request.PhoneNumber))
                customer.PhoneNumber = BangladeshPhoneNormalizer.Normalize(request.PhoneNumber);
        }
        else
        {
            customer = new Customer
            {
                TenantId = _tenantContext.TenantId,
                DisplayName = string.IsNullOrWhiteSpace(request.CustomerName) ? "Messenger Prospect" : request.CustomerName.Trim(),
                PhoneNumber = BangladeshPhoneNormalizer.Normalize(request.PhoneNumber)
            };
            _db.Customers.Add(customer);
        }

        var lead = new Lead
        {
            TenantId = _tenantContext.TenantId,
            CustomerId = customer.Id,
            ConversationId = request.ConversationId,
            LeadSource = string.IsNullOrWhiteSpace(request.LeadSource) ? "FacebookMessenger" : request.LeadSource,
            Status = LeadStatus.New,
            InterestedProductId = request.InterestedProductId,
            AssignedToUserId = request.AssignedToUserId ?? (_tenantContext.UserId == Guid.Empty ? null : _tenantContext.UserId),
            Notes = request.Notes,
            FollowUpAt = request.FollowUpAt
        };
        _db.Leads.Add(lead);
        await _db.SaveChangesAsync(ct);

        var saved = await _db.Leads
            .Include(l => l.Customer)
            .Include(l => l.InterestedProduct)
            .FirstAsync(l => l.Id == lead.Id, ct);

        return ToDto(saved);
    }

    public async Task<LeadDto> UpdateLeadStatusAsync(Guid leadId, UpdateLeadStatusRequest request, CancellationToken ct = default)
    {
        if (!_tenantContext.HasPermission(Permissions.CrmManage))
            throw new ForbiddenException();

        var lead = await _db.Leads
            .Include(l => l.Customer)
            .Include(l => l.InterestedProduct)
            .FirstOrDefaultAsync(l => l.Id == leadId, ct)
            ?? throw new NotFoundException(nameof(Lead), leadId);

        if (!Enum.TryParse<LeadStatus>(request.Status, true, out var status))
            throw new ValidationException($"Invalid lead status '{request.Status}'.");

        lead.Status = status;
        if (request.Notes is not null) lead.Notes = request.Notes;
        if (request.FollowUpAt.HasValue) lead.FollowUpAt = request.FollowUpAt;

        await _db.SaveChangesAsync(ct);
        return ToDto(lead);
    }

    private static LeadDto ToDto(Lead l) => new(
        l.Id, l.CustomerId, l.Customer.DisplayName, l.Customer.PhoneNumber, l.ConversationId,
        l.LeadSource, l.Status.ToString(), l.InterestedProductId, l.InterestedProduct?.Name,
        l.AssignedToUserId, l.Notes, l.FollowUpAt, l.CreatedAt);
}
