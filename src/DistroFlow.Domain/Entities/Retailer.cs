namespace DistroFlow.Domain.Entities;

// A shop that buys from the distributor. Has no login; employees manage it.
public class Retailer
{
    public const int MaxPaymentTermsDays = 365;

    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid TenantId { get; set; }

    // Stored upper-case, unique per distributor.
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    // E.164 format. Required: the ordering link is shared by SMS/WhatsApp.
    public string Phone { get; set; } = string.Empty;

    public string? Email { get; set; }

    public string? Address { get; set; }

    public Guid PriceListId { get; set; }

    // Starts at 0 so only an approver can give credit.
    public decimal CreditLimit { get; private set; }

    public int PaymentTermsDays { get; private set; }

    // SHA-256 of the ordering link's token; the token itself is never stored.
    public string? OrderLinkTokenHash { get; private set; }

    public DateTime? OrderLinkCreatedAtUtc { get; private set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }

    public void SetCreditLimit(decimal creditLimit, DateTime utcNow)
    {
        if (creditLimit < 0)
            throw new ArgumentOutOfRangeException(nameof(creditLimit), "Credit limit cannot be negative.");

        if (decimal.Round(creditLimit, 2) != creditLimit)
            throw new ArgumentOutOfRangeException(nameof(creditLimit), "Credit limit can have at most 2 decimal places.");

        CreditLimit = creditLimit;
        UpdatedAtUtc = utcNow;
    }

    // One link per retailer: a new link replaces the old one, which stops working.
    public void SetOrderLink(string tokenHash, DateTime utcNow)
    {
        if (string.IsNullOrWhiteSpace(tokenHash))
            throw new ArgumentException("Token hash is required.", nameof(tokenHash));

        OrderLinkTokenHash = tokenHash;
        OrderLinkCreatedAtUtc = utcNow;
        UpdatedAtUtc = utcNow;
    }

    public void RevokeOrderLink(DateTime utcNow)
    {
        if (OrderLinkTokenHash is null)
            return;

        OrderLinkTokenHash = null;
        OrderLinkCreatedAtUtc = null;
        UpdatedAtUtc = utcNow;
    }

    public void SetPaymentTerms(int days)
    {
        if (days is < 0 or > MaxPaymentTermsDays)
            throw new ArgumentOutOfRangeException(nameof(days), $"Payment terms must be 0 to {MaxPaymentTermsDays} days.");

        PaymentTermsDays = days;
    }
}
