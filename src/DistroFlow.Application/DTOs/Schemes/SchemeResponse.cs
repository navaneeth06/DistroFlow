namespace DistroFlow.Application.DTOs.Schemes;

public class SchemeResponse
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public Guid ProductId { get; set; }

    public string Type { get; set; } = string.Empty;

    public int? BuyQuantity { get; set; }

    public int? FreeQuantity { get; set; }

    public int? MinQuantity { get; set; }

    public decimal? DiscountPercent { get; set; }

    public DateTime ValidFromUtc { get; set; }

    public DateTime ValidToUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }
}
