namespace DistroFlow.Domain.Entities;

// A named rate card, e.g. "Wholesale". Each retailer will be assigned one.
public class PriceList
{
    private readonly List<PriceListItem> _items = [];

    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }

    public IReadOnlyCollection<PriceListItem> Items => _items;

    public PriceListItem SetPrice(Guid productId, decimal price, DateTime utcNow)
    {
        if (price <= 0)
            throw new ArgumentOutOfRangeException(nameof(price), "Price must be greater than zero.");

        if (decimal.Round(price, 2) != price)
            throw new ArgumentOutOfRangeException(nameof(price), "Price can have at most 2 decimal places.");

        var item = _items.SingleOrDefault(i => i.ProductId == productId);

        if (item is null)
        {
            item = new PriceListItem { TenantId = TenantId, PriceListId = Id, ProductId = productId };
            _items.Add(item);
        }

        item.Price = price;
        UpdatedAtUtc = utcNow;

        return item;
    }

    public void RemovePrice(Guid productId, DateTime utcNow)
    {
        if (_items.RemoveAll(i => i.ProductId == productId) > 0)
            UpdatedAtUtc = utcNow;
    }
}
