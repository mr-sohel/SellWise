using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SellWise.Domain.Entities;

namespace SellWise.Infrastructure.Persistence.Configurations;

public sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.Property(o => o.Total).HasPrecision(18, 2);
        builder.Property(o => o.DeliveryCharge).HasPrecision(18, 2);
        builder.Property(o => o.Discount).HasPrecision(18, 2);

        builder.Property(o => o.OrderNumber).HasMaxLength(50);

        builder.HasIndex(o => new { o.StoreId, o.OrderDate });
        builder.HasIndex(o => new { o.StoreId, o.OrderNumber }).IsUnique();
        builder.HasIndex(o => new { o.StoreId, o.IdempotencyKey })
            .IsUnique()
            .HasFilter("[IdempotencyKey] IS NOT NULL");
    }
}
