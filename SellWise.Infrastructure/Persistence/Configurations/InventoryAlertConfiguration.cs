using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SellWise.Domain.Entities;

namespace SellWise.Infrastructure.Persistence.Configurations;

public sealed class InventoryAlertConfiguration : IEntityTypeConfiguration<InventoryAlert>
{
    public void Configure(EntityTypeBuilder<InventoryAlert> builder)
    {
        builder.Property(a => a.Type).HasMaxLength(50);

        // Prevent multiple cascade paths: alerts are deleted with their store explicitly, not by cascade.
        builder.HasOne(a => a.Store)
            .WithMany()
            .HasForeignKey(a => a.StoreId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(a => new { a.StoreId, a.IsRead });
        builder.HasIndex(a => new { a.StoreId, a.ProductId, a.Type }).IsUnique();
    }
}
