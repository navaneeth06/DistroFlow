namespace DistroFlow.Application.DTOs.Invoices;

public class InvoiceResponse
{
    public Guid Id { get; set; }

    public string InvoiceNumber { get; set; } = string.Empty;

    public Guid OrderId { get; set; }

    public Guid RetailerId { get; set; }

    public decimal Amount { get; set; }

    public DateTime IssuedAtUtc { get; set; }

    public DateTime DueAtUtc { get; set; }
}
