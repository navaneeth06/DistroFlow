namespace DistroFlow.Domain.Entities;

public class Tenant
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public string Name { get; set; } = string.Empty;

    public string? Email { get; set; }

    public string? Phone { get; set; }

    public string CurrencyCode { get; set; } = "INR";

    public string InvoicePrefix { get; set; } = "INV";

    public int FiscalYearStartMonth { get; set; } = 4;

    public string TimeZoneId { get; set; } = "Asia/Kolkata";

    public string? LogoKey { get; set; }

    public bool IsActive { get; set; } = true;

    // Only changed by the database, when an order takes the next number.
    public int LastOrderNumber { get; private set; }

    // Same, for invoices.
    public int LastInvoiceNumber { get; private set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }
}
