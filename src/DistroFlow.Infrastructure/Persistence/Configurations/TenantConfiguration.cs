
using DistroFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DistroFlow.Infrastructure.Persistence.Configurations;

public class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> builder)
    {
        builder.HasKey(t => t.Id);

        builder.Property(t => t.Name)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(t => t.Email)
            .HasMaxLength(255);

        builder.Property(t => t.Phone)
            .HasMaxLength(20);

        builder.Property(t => t.AddressLine).HasMaxLength(200);
        builder.Property(t => t.City).HasMaxLength(100);
        builder.Property(t => t.State).HasMaxLength(50);
        builder.Property(t => t.PinCode).HasMaxLength(6);

        builder.Property(t => t.InvoicePrefix)
            .HasMaxLength(10)
            .IsRequired();

        builder.Property(t => t.TimeZoneId)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(t => t.IsActive)
            .IsRequired();

        builder.Property(t => t.CreatedAtUtc)
            .IsRequired();

        builder.Property(t => t.UpdatedAtUtc);

        builder.Property(t => t.LogoKey).HasMaxLength(100);
    }
}
