namespace DistroFlow.Domain.Entities;

// Issued when an order is dispatched: the goods have left, so the retailer now owes the money.
// Everything is copied at issue time, so later changes to the order, prefix or terms don't alter it.
public class Invoice
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid TenantId { get; private set; }

    public Guid OrderId { get; private set; }

    public Guid RetailerId { get; private set; }

    // 1, 2, 3 ... per distributor, with no gaps.
    public int Number { get; private set; }

    // e.g. INV-000042, with the prefix the distributor used on the day.
    public string InvoiceNumber { get; private set; } = string.Empty;

    public decimal Amount { get; private set; }

    public DateTime IssuedAtUtc { get; private set; }

    public DateTime DueAtUtc { get; private set; }

    public static Invoice Issue(Order order, int number, string prefix, int paymentTermsDays, DateTime utcNow)
    {
        if (order.Status != OrderStatus.Dispatched)
            throw new InvalidOperationException("Only a dispatched order can be invoiced.");

        if (number < 1)
            throw new ArgumentOutOfRangeException(nameof(number), "Invoice number must be at least 1.");

        if (paymentTermsDays < 0)
            throw new ArgumentOutOfRangeException(nameof(paymentTermsDays), "Payment terms cannot be negative.");

        return new Invoice
        {
            TenantId = order.TenantId,
            OrderId = order.Id,
            RetailerId = order.RetailerId,
            Number = number,
            InvoiceNumber = $"{prefix}-{number:D6}",
            Amount = order.Total,
            IssuedAtUtc = utcNow,
            DueAtUtc = utcNow.AddDays(paymentTermsDays)
        };
    }
}
