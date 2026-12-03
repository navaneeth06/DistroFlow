namespace DistroFlow.Application.DTOs.PriceLists;

public class PriceListResponse
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }
}

public class PriceListDetailsResponse : PriceListResponse
{
    public IReadOnlyList<PriceListItemResponse> Items { get; set; } = [];
}

public class PriceListItemResponse
{
    public Guid ProductId { get; set; }

    public string Sku { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public string Unit { get; set; } = string.Empty;

    public decimal Price { get; set; }
}
