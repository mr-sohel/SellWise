using SellWise.Domain.Contracts;

namespace SellWise.Domain.Entities;

public class Store : IAggregateRoot<Guid> {
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Currency { get; set; } = "BDT";
    public string Timezone { get; set; } = "Asia/Dhaka";
    public string? BusinessType { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<StoreMember> Members { get; set; } = new List<StoreMember>();
    public ICollection<Product> Products { get; set; } = new List<Product>();
    public ICollection<Order> Orders { get; set; } = new List<Order>();
    public ICollection<Customer> Customers { get; set; } = new List<Customer>();
}
