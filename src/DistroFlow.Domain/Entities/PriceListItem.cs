namespace DistroFlow.Domain.Entities;

// The price of one product on one price list.
public class PriceListItem
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid TenantId { get; set; }

    public Guid PriceListId { get; set; }

    public Guid ProductId { get; set; }

    public Product Product { get; set; } = null!;

    public decimal Price { get; set; }
}
