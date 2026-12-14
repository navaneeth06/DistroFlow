using DistroFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DistroFlow.Infrastructure.Persistence.Configurations;

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.HasKey(o => o.Id);

        builder.Ignore(o => o.OrderNumber);

        builder.Property(o => o.Status).HasConversion<string>().HasMaxLength(20).IsRequired();

        // Postgres's xmin system column changes on every update, so EF adds "WHERE xmin = <loaded value>"
        // and a stale save updates 0 rows. Two staff moving the same order at once can't both win.
        builder.Property<uint>("Version").IsRowVersion();
        builder.Property(o => o.Subtotal).HasPrecision(18, 2);
        builder.Property(o => o.DiscountTotal).HasPrecision(18, 2);
        builder.Property(o => o.Total).HasPrecision(18, 2);

        builder.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(o => o.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Retailer>()
            .WithMany()
            .HasForeignKey(o => o.RetailerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(o => o.Lines)
            .WithOne()
            .HasForeignKey(l => l.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        // Newest-first order list, and summing a retailer's open orders for the credit check.
        builder.HasIndex(o => new { o.TenantId, o.Number }).IsUnique();
        builder.HasIndex(o => new { o.TenantId, o.PlacedAtUtc });
        builder.HasIndex(o => new { o.RetailerId, o.Status });

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "CK_Orders_Totals",
                "\"Subtotal\" >= 0 AND \"DiscountTotal\" >= 0 AND \"Total\" = \"Subtotal\" - \"DiscountTotal\" AND \"Total\" >= 0");
            table.HasCheckConstraint(
                "CK_Orders_Status",
                "\"Status\" IN ('Placed', 'Approved', 'Dispatched', 'Delivered', 'Cancelled')");
        });
    }
}
