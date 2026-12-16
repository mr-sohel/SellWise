using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SellWise.Domain.Entities;
using SellWise.Infrastructure.Identity;

namespace SellWise.Infrastructure.Persistence.Configurations;

public sealed class StoreMemberConfiguration : IEntityTypeConfiguration<StoreMember>
{
    public void Configure(EntityTypeBuilder<StoreMember> builder)
    {
        builder.HasKey(sm => new { sm.StoreId, sm.UserId });

        builder.HasOne(sm => sm.Store)
            .WithMany(s => s.Members)
            .HasForeignKey(sm => sm.StoreId);

        builder.HasOne<ApplicationUser>()
            .WithMany(u => u.StoreMembers)
            .HasForeignKey(sm => sm.UserId);
    }
}
