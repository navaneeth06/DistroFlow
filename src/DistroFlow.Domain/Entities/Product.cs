namespace DistroFlow.Domain.Entities;

public class Product
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid TenantId { get; set; }

    // Stored upper-case, unique per distributor.
    public string Sku { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string Unit { get; set; } = string.Empty;

    public string? Brand { get; set; }

    public string? Category { get; set; }

    public string? ImageKey { get; set; }

    // What is physically in the warehouse.
    public int StockOnHand { get; private set; }

    // Promised to placed orders. Only the database changes it, in one atomic UPDATE per order.
    public int StockReserved { get; private set; }

    public int StockAvailable => StockOnHand - StockReserved;

    // At or below this many available units the product counts as low on stock.
    public const int LowStockAt = 10;

    // True only for the order that took the stock from above the line to at or below it.
    public bool JustRanLow(int unitsTaken) =>
        StockAvailable <= LowStockAt && StockAvailable + unitsTaken > LowStockAt;

    // Inactive products stay in history but can't be ordered.
    public bool IsActive { get; private set; } = true;

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }

    // After a stock count. Never below what placed orders already hold.
    public void SetStockOnHand(int quantity, DateTime utcNow)
    {
        if (quantity < 0)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Stock cannot be negative.");
        if (quantity < StockReserved)
            throw new InvalidOperationException("Stock on hand cannot be less than the stock reserved for orders.");

        StockOnHand = quantity;
        UpdatedAtUtc = utcNow;
    }

    public void Activate(DateTime utcNow)
    {
        if (IsActive)
            return;

        IsActive = true;
        UpdatedAtUtc = utcNow;
    }

    public void Deactivate(DateTime utcNow)
    {
        if (!IsActive)
            return;

        IsActive = false;
        UpdatedAtUtc = utcNow;
    }
}
