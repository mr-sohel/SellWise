using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SellWise.Domain.Entities;

namespace SellWise.Infrastructure.Persistence.Configurations;

public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.Property(p => p.CostPrice).HasPrecision(18, 2);
        builder.Property(p => p.SellingPrice).HasPrecision(18, 2);

        builder.HasIndex(p => new { p.StoreId, p.IsActive });

        // A counter rather than a SQL rowversion: stock changes on every sale, and a rowversion
        // would make every product edit conflict.
        builder.Property(p => p.Version).IsConcurrencyToken();
    }
}
