using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SellWise.Domain.Entities;

namespace SellWise.Infrastructure.Data.Configurations;

public sealed class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement> {
    public void Configure(EntityTypeBuilder<StockMovement> builder) {
        builder.Property(m => m.Reason).HasMaxLength(50).IsRequired();
        builder.Property(m => m.UserId).HasMaxLength(450);

        builder.HasIndex(m => new { m.StoreId, m.ProductId, m.CreatedAt });

        builder.HasOne(m => m.Product)
            .WithMany()
            .HasForeignKey(m => m.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(m => m.Store)
            .WithMany()
            .HasForeignKey(m => m.StoreId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
