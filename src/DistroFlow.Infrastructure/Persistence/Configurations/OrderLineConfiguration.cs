using DistroFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DistroFlow.Infrastructure.Persistence.Configurations;

public class OrderLineConfiguration : IEntityTypeConfiguration<OrderLine>
{
    public void Configure(EntityTypeBuilder<OrderLine> builder)
    {
        builder.HasKey(l => l.Id);

        // The id is set in code, so EF must treat a new line added to Order.Lines as an insert.
        builder.Property(l => l.Id).ValueGeneratedNever();

        builder.Property(l => l.Sku).HasMaxLength(50).IsRequired();
        builder.Property(l => l.ProductName).HasMaxLength(200).IsRequired();
        builder.Property(l => l.Unit).HasMaxLength(10).IsRequired();
        builder.Property(l => l.UnitPrice).HasPrecision(18, 2);
        builder.Property(l => l.DiscountAmount).HasPrecision(18, 2);
        builder.Property(l => l.LineTotal).HasPrecision(18, 2);

        builder.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(l => l.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Product>()
            .WithMany()
            .HasForeignKey(l => l.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Scheme>()
            .WithMany()
            .HasForeignKey(l => l.SchemeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(l => new { l.OrderId, l.ProductId }).IsUnique();

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_OrderLines_Amounts",
            "\"Quantity\" >= 1 AND \"FreeQuantity\" >= 0 AND \"UnitPrice\" > 0 AND \"DiscountAmount\" >= 0 " +
            "AND \"LineTotal\" = \"Quantity\" * \"UnitPrice\" - \"DiscountAmount\" AND \"LineTotal\" >= 0"));
    }
}
