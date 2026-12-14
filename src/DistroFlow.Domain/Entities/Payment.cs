namespace DistroFlow.Domain.Entities;

// Money received from a retailer "on account", not against one invoice.
public class Payment
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid TenantId { get; private set; }

    public Guid RetailerId { get; private set; }

    public decimal Amount { get; private set; }

    // The day the money arrived, as written on the receipt.
    public DateOnly ReceivedOn { get; private set; }

    // UPI reference, cheque number, ...
    public string? Reference { get; private set; }

    public DateTime RecordedAtUtc { get; private set; }

    public static Payment Record(Retailer retailer, decimal amount, DateOnly receivedOn, string? reference, DateTime utcNow)
    {
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount), "Payment amount must be greater than zero.");

        return new Payment
        {
            TenantId = retailer.TenantId,
            RetailerId = retailer.Id,
            Amount = amount,
            ReceivedOn = receivedOn,
            Reference = reference,
            RecordedAtUtc = utcNow
        };
    }
}
