using BizPilotAI.Domain.Common;
using BizPilotAI.Domain.Enums;

namespace BizPilotAI.Domain.Entities;

public class Lead : TenantEntity
{
    public Guid CustomerId { get; set; }
    public Guid? ConversationId { get; set; }
    public string LeadSource { get; set; } = "FacebookMessenger";
    public LeadStatus Status { get; set; } = LeadStatus.New;
    public Guid? InterestedProductId { get; set; }
    public Guid? AssignedToUserId { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset? FollowUpAt { get; set; }

    public Customer Customer { get; set; } = null!;
    public Product? InterestedProduct { get; set; }
}

public class Order : TenantEntity
{
    public Guid CustomerId { get; set; }
    public Guid? ConversationId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public decimal SubTotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal DeliveryCharge { get; set; }
    public decimal TotalAmount { get; set; }
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cod;
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Unpaid;
    public string? PaymentReference { get; set; }
    public string ShippingAddressJson { get; set; } = "{}";
    public string? Notes { get; set; }

    public Customer Customer { get; set; } = null!;
    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
}

public class OrderItem : TenantEntity
{
    public Guid OrderId { get; set; }
    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }
    public string ProductNameSnapshot { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }

    public Order Order { get; set; } = null!;
}
