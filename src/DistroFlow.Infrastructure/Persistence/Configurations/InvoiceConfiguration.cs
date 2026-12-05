using DistroFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DistroFlow.Infrastructure.Persistence.Configurations;

public class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.HasKey(i => i.Id);

        builder.Property(i => i.InvoiceNumber).HasMaxLength(20).IsRequired();
        builder.Property(i => i.Amount).HasPrecision(18, 2);

        builder.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(i => i.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Order>()
            .WithMany()
            .HasForeignKey(i => i.OrderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Retailer>()
            .WithMany()
            .HasForeignKey(i => i.RetailerId)
            .OnDelete(DeleteBehavior.Restrict);

        // One invoice per order, and gapless numbers per distributor.
        builder.HasIndex(i => i.OrderId).IsUnique();
        builder.HasIndex(i => new { i.TenantId, i.Number }).IsUnique();
        builder.HasIndex(i => new { i.RetailerId, i.IssuedAtUtc });

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_Invoices_Amounts",
            "\"Number\" >= 1 AND \"Amount\" >= 0 AND \"DueAtUtc\" >= \"IssuedAtUtc\""));
    }
}
