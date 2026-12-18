using System.Text.Json;
using BizPilotAI.Application.Abstractions;
using BizPilotAI.Application.Common;
using BizPilotAI.Application.Modules.Catalog;
using BizPilotAI.Contracts.Requests;
using BizPilotAI.Contracts.Responses;
using BizPilotAI.Domain.Constants;
using BizPilotAI.Domain.Entities;
using BizPilotAI.Domain.Enums;
using BizPilotAI.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace BizPilotAI.Application.Modules.Orders;

public sealed class OrderService
{
    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly CatalogService _catalog;

    public OrderService(IApplicationDbContext db, ITenantContext tenantContext, CatalogService catalog)
    {
        _db = db;
        _tenantContext = tenantContext;
        _catalog = catalog;
    }

    public async Task<List<OrderDto>> GetOrdersAsync(string? status = null, Guid? customerId = null, CancellationToken ct = default)
    {
        var q = _db.Orders
            .Include(o => o.Customer)
            .Include(o => o.Items)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<OrderStatus>(status, true, out var parsed))
            q = q.Where(o => o.Status == parsed);

        if (customerId.HasValue)
            q = q.Where(o => o.CustomerId == customerId.Value);

        var orders = await q.OrderByDescending(o => o.CreatedAt).ToListAsync(ct);
        return orders.Select(ToDto).ToList();
    }

    public async Task<OrderDto> GetOrderByIdAsync(Guid orderId, CancellationToken ct = default)
    {
        var order = await _db.Orders
            .Include(o => o.Customer)
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId, ct)
            ?? throw new NotFoundException(nameof(Order), orderId);

        return ToDto(order);
    }

    public async Task<OrderDto?> GetOrderByNumberAsync(string orderNumber, CancellationToken ct = default)
    {
        var order = await _db.Orders
            .Include(o => o.Customer)
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.OrderNumber == orderNumber.Trim().ToUpperInvariant(), ct);

        return order is null ? null : ToDto(order);
    }

    public async Task<OrderDto> CreateOrderAsync(CreateOrderRequest request, bool bypassPermissionCheck = false, CancellationToken ct = default)
    {
        if (!bypassPermissionCheck && !_tenantContext.HasPermission(Permissions.OrdersManage))
            throw new ForbiddenException();

        if (request.Items is null || request.Items.Count == 0)
            throw new ValidationException("Order must contain at least one item.");

        var normalizedPhone = BangladeshPhoneNormalizer.Normalize(request.ShippingAddress.PhoneNumber);

        Customer customer;
        if (request.CustomerId.HasValue)
        {
            customer = await _db.Customers.FirstOrDefaultAsync(c => c.Id == request.CustomerId.Value, ct)
                ?? throw new NotFoundException(nameof(Customer), request.CustomerId.Value);
            customer.PhoneNumber ??= normalizedPhone;
            customer.District ??= request.ShippingAddress.District;
            customer.Area ??= request.ShippingAddress.Area;
        }
        else
        {
            customer = new Customer
            {
                TenantId = _tenantContext.TenantId,
                DisplayName = request.ShippingAddress.FullName.Trim(),
                PhoneNumber = normalizedPhone,
                District = request.ShippingAddress.District.Trim(),
                Area = request.ShippingAddress.Area.Trim()
            };
            _db.Customers.Add(customer);
        }

        var normalizedShipping = request.ShippingAddress with { PhoneNumber = normalizedPhone ?? request.ShippingAddress.PhoneNumber };
        var paymentMethod = Enum.TryParse<PaymentMethod>(request.PaymentMethod, true, out var pm) ? pm : PaymentMethod.Cod;
        var orderNumber = $"BP-{DateTimeOffset.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";

        var order = new Order
        {
            TenantId = _tenantContext.TenantId,
            CustomerId = customer.Id,
            ConversationId = request.ConversationId,
            OrderNumber = orderNumber,
            Status = OrderStatus.Pending,
            DiscountAmount = Math.Max(0, request.DiscountAmount),
            DeliveryCharge = Math.Max(0, request.DeliveryCharge),
            PaymentMethod = paymentMethod,
            PaymentStatus = string.IsNullOrWhiteSpace(request.PaymentReference) ? PaymentStatus.Unpaid : PaymentStatus.PendingVerification,
            PaymentReference = request.PaymentReference?.Trim(),
            ShippingAddressJson = JsonSerializer.Serialize(normalizedShipping),
            Notes = request.Notes
        };
        _db.Orders.Add(order);

        decimal subtotal = 0m;
        foreach (var itemReq in request.Items)
        {
            if (itemReq.Quantity <= 0)
                throw new ValidationException("Item quantity must be at least 1.");

            var product = await _db.Products
                .Include(p => p.Variants).ThenInclude(v => v.Inventory)
                .FirstOrDefaultAsync(p => p.Id == itemReq.ProductId, ct)
                ?? throw new NotFoundException(nameof(Product), itemReq.ProductId);

            ProductVariant? variant = itemReq.ProductVariantId.HasValue
                ? product.Variants.FirstOrDefault(v => v.Id == itemReq.ProductVariantId.Value)
                : product.Variants.FirstOrDefault();

            if (variant is not null)
            {
                // Deduct inventory via CatalogService (records InventoryTransaction and validates negative stock)
                await _catalog.AdjustInventoryAsync(
                    new AdjustInventoryRequest(variant.Id, -itemReq.Quantity, InventoryTransactionType.Sale.ToString(), $"Order {orderNumber}"),
                    bypassPermissionCheck: true,
                    referenceType: "Order",
                    referenceId: orderNumber,
                    ct: ct);
            }

            var unitPrice = variant?.PriceOverride ?? product.DiscountPrice ?? product.Price;
            var lineTotal = unitPrice * itemReq.Quantity;
            subtotal += lineTotal;

            var variantLabel = variant is not null && (!string.IsNullOrWhiteSpace(variant.Size) || !string.IsNullOrWhiteSpace(variant.Color))
                ? $" ({string.Join(" / ", new[] { variant.Size, variant.Color }.Where(s => !string.IsNullOrWhiteSpace(s)))})"
                : "";

            _db.OrderItems.Add(new OrderItem
            {
                TenantId = _tenantContext.TenantId,
                OrderId = order.Id,
                ProductId = product.Id,
                ProductVariantId = variant?.Id,
                ProductNameSnapshot = product.Name + variantLabel,
                Sku = variant?.Sku ?? product.Sku,
                Quantity = itemReq.Quantity,
                UnitPrice = unitPrice,
                TotalPrice = lineTotal
            });
        }

        order.SubTotal = subtotal;
        order.TotalAmount = Math.Max(0, subtotal - order.DiscountAmount + order.DeliveryCharge);

        await _db.SaveChangesAsync(ct);
        return await GetOrderByIdAsync(order.Id, ct);
    }

    public async Task<OrderDto> UpdateOrderStatusAsync(Guid orderId, UpdateOrderStatusRequest request, CancellationToken ct = default)
    {
        if (!_tenantContext.HasPermission(Permissions.OrdersManage))
            throw new ForbiddenException();

        var order = await _db.Orders
            .Include(o => o.Customer)
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId, ct)
            ?? throw new NotFoundException(nameof(Order), orderId);

        if (!Enum.TryParse<OrderStatus>(request.Status, true, out var status))
            throw new ValidationException($"Invalid order status '{request.Status}'.");

        order.Status = status;

        if (!string.IsNullOrWhiteSpace(request.PaymentStatus) &&
            Enum.TryParse<PaymentStatus>(request.PaymentStatus, true, out var pStatus))
        {
            order.PaymentStatus = pStatus;
        }
        if (request.PaymentReference is not null)
        {
            order.PaymentReference = request.PaymentReference.Trim();
        }

        await _db.SaveChangesAsync(ct);
        return ToDto(order);
    }

    public static OrderDto ToDto(Order o) => new(
        o.Id, o.CustomerId, o.Customer.DisplayName, o.Customer.PhoneNumber,
        o.OrderNumber, o.Status.ToString(), o.SubTotal, o.DiscountAmount,
        o.DeliveryCharge, o.TotalAmount, o.PaymentMethod.ToString(),
        o.PaymentStatus.ToString(), o.PaymentReference, o.ShippingAddressJson,
        o.Notes,
        o.Items.Select(i => new OrderItemDto(
            i.Id, i.ProductId, i.ProductVariantId, i.ProductNameSnapshot,
            i.Sku, i.Quantity, i.UnitPrice, i.TotalPrice)).ToList(),
        o.CreatedAt);
}
