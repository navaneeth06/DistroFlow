namespace DistroFlow.Application.DTOs.Retailers;

public class RetailerResponse
{
    public Guid Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public string? Email { get; set; }

    public string? Address { get; set; }

    public Guid PriceListId { get; set; }

    public decimal CreditLimit { get; set; }

    public int PaymentTermsDays { get; set; }

    public bool HasOrderLink { get; set; }

    public DateTime? OrderLinkCreatedAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }
}
