using SellWise.Domain.Security;

namespace SellWise.Domain.Entities;

public class StoreMember
{
    public Guid StoreId { get; set; }
    public Store Store { get; set; } = null!;

    public string UserId { get; set; } = string.Empty;

    public string Role { get; set; } = StoreRoles.Staff;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
