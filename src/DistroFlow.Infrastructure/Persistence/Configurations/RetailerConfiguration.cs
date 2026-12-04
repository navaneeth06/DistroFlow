using DistroFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DistroFlow.Infrastructure.Persistence.Configurations;

public class RetailerConfiguration : IEntityTypeConfiguration<Retailer>
{
    public void Configure(EntityTypeBuilder<Retailer> builder)
    {
        builder.HasKey(r => r.Id);

        builder.Property(r => r.Code).HasMaxLength(20).IsRequired();
        builder.Property(r => r.Name).HasMaxLength(200).IsRequired();
        builder.Property(r => r.Phone).HasMaxLength(20).IsRequired();
        builder.Property(r => r.Email).HasMaxLength(256);
        builder.Property(r => r.Address).HasMaxLength(500);
        builder.Property(r => r.CreditLimit).HasPrecision(18, 2);
        builder.Property(r => r.OrderLinkTokenHash).HasMaxLength(64);

        builder.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(r => r.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<PriceList>()
            .WithMany()
            .HasForeignKey(r => r.PriceListId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(r => new { r.TenantId, r.Code }).IsUnique();
        builder.HasIndex(r => new { r.TenantId, r.Name });

        // GIN trigram index for search by name, code or phone.
        builder.HasIndex(r => new { r.Name, r.Code, r.Phone })
            .HasMethod("gin")
            .HasOperators("gin_trgm_ops", "gin_trgm_ops", "gin_trgm_ops")
            .HasDatabaseName("IX_Retailers_Search");

        // Opening a link finds the retailer by this hash, across all distributors.
        builder.HasIndex(r => r.OrderLinkTokenHash).IsUnique();

        builder.ToTable(table =>
        {
            table.HasCheckConstraint("CK_Retailers_CreditLimit", "\"CreditLimit\" >= 0");
            table.HasCheckConstraint(
                "CK_Retailers_PaymentTermsDays",
                $"\"PaymentTermsDays\" BETWEEN 0 AND {Retailer.MaxPaymentTermsDays}");
        });
    }
}
