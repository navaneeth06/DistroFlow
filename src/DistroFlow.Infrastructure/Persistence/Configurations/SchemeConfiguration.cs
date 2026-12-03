using DistroFlow.Domain.Constants;
using DistroFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DistroFlow.Infrastructure.Persistence.Configurations;

public class SchemeConfiguration : IEntityTypeConfiguration<Scheme>
{
    public void Configure(EntityTypeBuilder<Scheme> builder)
    {
        builder.HasKey(s => s.Id);

        builder.Property(s => s.Name).HasMaxLength(200).IsRequired();
        builder.Property(s => s.Type).HasMaxLength(20).IsRequired();
        builder.Property(s => s.DiscountPercent).HasPrecision(5, 2);

        builder.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(s => s.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Product>()
            .WithMany()
            .HasForeignKey(s => s.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        // Order placement looks up the schemes of a product.
        builder.HasIndex(s => new { s.TenantId, s.ProductId });

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "CK_Schemes_TypeFields",
                $"""
                ("Type" = '{SchemeTypes.BuyXGetYFree}' AND "BuyQuantity" >= 1 AND "FreeQuantity" >= 1
                    AND "MinQuantity" IS NULL AND "DiscountPercent" IS NULL)
                OR ("Type" = '{SchemeTypes.VolumeDiscount}' AND "MinQuantity" >= 1
                    AND "DiscountPercent" > 0 AND "DiscountPercent" <= 100
                    AND "BuyQuantity" IS NULL AND "FreeQuantity" IS NULL)
                """);
            table.HasCheckConstraint("CK_Schemes_Validity", "\"ValidToUtc\" > \"ValidFromUtc\"");
        });
    }
}
