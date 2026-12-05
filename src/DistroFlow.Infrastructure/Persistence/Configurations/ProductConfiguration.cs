using DistroFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DistroFlow.Infrastructure.Persistence.Configurations;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Sku).HasMaxLength(50).IsRequired();
        builder.Property(p => p.Name).HasMaxLength(200).IsRequired();
        builder.Property(p => p.Description).HasMaxLength(1000);
        builder.Property(p => p.Unit).HasMaxLength(10).IsRequired();
        builder.Property(p => p.Brand).HasMaxLength(100);
        builder.Property(p => p.Category).HasMaxLength(100);
        builder.Property(p => p.ImageKey).HasMaxLength(100);

        builder.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(p => p.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(p => new { p.TenantId, p.Sku }).IsUnique();
        builder.HasIndex(p => new { p.TenantId, p.Name });
        builder.HasIndex(p => new { p.TenantId, p.Brand });
        builder.HasIndex(p => new { p.TenantId, p.Category });

        // GIN trigram index for search by name or SKU; a B-tree can't serve '%term%'.
        builder.HasIndex(p => new { p.Name, p.Sku })
            .HasMethod("gin")
            .HasOperators("gin_trgm_ops", "gin_trgm_ops")
            .HasDatabaseName("IX_Products_Search");

        builder.ToTable(table =>
        {
            table.HasCheckConstraint("CK_Products_Unit", "\"Unit\" IN ('PCS', 'BOX', 'KG', 'LTR')");

            // Last line of defence: even a bug can't store an oversold product.
            table.HasCheckConstraint(
                "CK_Products_Stock",
                "\"StockReserved\" >= 0 AND \"StockReserved\" <= \"StockOnHand\"");
        });
    }
}
