using Microsoft.AspNetCore.Identity;
using SellWise.Domain.Entities;

namespace SellWise.Infrastructure.Identity;

public class ApplicationUser : IdentityUser
{
    public string? OwnerName { get; set; }

    public ICollection<StoreMember> StoreMembers { get; set; } = new List<StoreMember>();
}
