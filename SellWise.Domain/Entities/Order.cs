using SellWise.Domain.Contracts;

namespace SellWise.Domain.Entities;

public class Order : IAggregateRoot<Guid> {
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StoreId { get; set; }
    public Store Store { get; set; } = null!;

    public Guid? CustomerId { get; set; }
    public Customer? Customer { get; set; }

    public string OrderNumber { get; set; } = string.Empty;

    /// <summary>One-time key sent by the POS form so a repeated submit can't create a second order.</summary>
    public Guid? IdempotencyKey { get; set; }
    public string Status { get; set; } = "pending";
    public string OrderType { get; set; } = "offline";
    public string? SalespersonName { get; set; }

    public decimal Total { get; set; }
    public decimal DeliveryCharge { get; set; }
    public decimal Discount { get; set; }

    public string? Notes { get; set; }
    public DateTime OrderDate { get; set; } = DateTime.UtcNow;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
}
