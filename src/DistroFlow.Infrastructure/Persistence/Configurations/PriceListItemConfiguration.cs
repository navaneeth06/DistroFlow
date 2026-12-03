using DistroFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DistroFlow.Infrastructure.Persistence.Configurations;

public class PriceListItemConfiguration : IEntityTypeConfiguration<PriceListItem>
{
    public void Configure(EntityTypeBuilder<PriceListItem> builder)
    {
        builder.HasKey(i => i.Id);

        // The id is set in code, so EF must treat a new item added to PriceList.Items as an insert.
        builder.Property(i => i.Id).ValueGeneratedNever();

        builder.Property(i => i.Price).HasPrecision(18, 2);

        builder.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(i => i.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.Product)
            .WithMany()
            .HasForeignKey(i => i.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(i => new { i.PriceListId, i.ProductId }).IsUnique();

        builder.ToTable(table => table.HasCheckConstraint("CK_PriceListItems_Price", "\"Price\" > 0"));
    }
}
