using DistroFlow.Domain.Pricing;

namespace DistroFlow.Domain.Entities;

public class Order
{
    // The only moves an order can make. Delivered and Cancelled are final.
    private static readonly Dictionary<OrderStatus, OrderStatus[]> AllowedMoves = new()
    {
        [OrderStatus.Placed] = [OrderStatus.Approved, OrderStatus.Cancelled],
        [OrderStatus.Approved] = [OrderStatus.Dispatched, OrderStatus.Cancelled],
        [OrderStatus.Dispatched] = [OrderStatus.Delivered]
    };

    private readonly List<OrderLine> _lines = [];

    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid TenantId { get; set; }

    public Guid RetailerId { get; set; }

    // 1, 2, 3 ... per distributor, with no gaps.
    public int Number { get; set; }

    public string OrderNumber => $"ORD-{Number:D6}";

    public OrderStatus Status { get; private set; } = OrderStatus.Placed;

    // Before scheme discounts.
    public decimal Subtotal { get; private set; }

    public decimal DiscountTotal { get; private set; }

    public decimal Total { get; private set; }

    public DateTime PlacedAtUtc { get; set; }

    public IReadOnlyCollection<OrderLine> Lines => _lines;

    // Prices are copied onto the line so later price list changes don't alter this order.
    public OrderLine AddLine(Product product, int quantity, decimal unitPrice, SchemeBenefit benefit)
    {
        if (quantity < 1)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be at least 1.");

        if (unitPrice <= 0)
            throw new ArgumentOutOfRangeException(nameof(unitPrice), "Unit price must be greater than zero.");

        if (_lines.Any(l => l.ProductId == product.Id))
            throw new InvalidOperationException("A product can appear only once in an order.");

        var gross = quantity * unitPrice;

        if (benefit.DiscountAmount < 0 || benefit.DiscountAmount > gross || benefit.FreeQuantity < 0)
            throw new ArgumentOutOfRangeException(nameof(benefit), "Scheme benefit is out of range for this line.");

        var line = new OrderLine
        {
            TenantId = TenantId,
            OrderId = Id,
            ProductId = product.Id,
            Sku = product.Sku,
            ProductName = product.Name,
            Unit = product.Unit,
            Quantity = quantity,
            FreeQuantity = benefit.FreeQuantity,
            UnitPrice = unitPrice,
            DiscountAmount = benefit.DiscountAmount,
            LineTotal = gross - benefit.DiscountAmount,
            SchemeId = benefit.SchemeId
        };
        _lines.Add(line);

        Subtotal += gross;
        DiscountTotal += benefit.DiscountAmount;
        Total = Subtotal - DiscountTotal;

        return line;
    }

    public bool CanMoveTo(OrderStatus next) =>
        AllowedMoves.TryGetValue(Status, out var moves) && moves.Contains(next);

    public void MoveTo(OrderStatus next)
    {
        if (!CanMoveTo(next))
            throw new InvalidOperationException($"An order cannot move from {Status} to {next}.");

        Status = next;
    }
}
