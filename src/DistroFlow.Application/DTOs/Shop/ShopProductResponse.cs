namespace DistroFlow.Application.DTOs.Shop;

// A product as one retailer sees it: their own price and the offers running now.
public class ShopProductResponse
{
    public Guid ProductId { get; set; }

    public string Sku { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string Unit { get; set; } = string.Empty;

    public string? Brand { get; set; }

    public string? Category { get; set; }

    public string? ImageUrl { get; set; }

    public decimal Price { get; set; }

    public IReadOnlyList<ShopOfferResponse> Offers { get; set; } = [];
}

public class ShopOfferResponse
{
    public string Name { get; set; } = string.Empty;

    public string Type { get; set; } = string.Empty;

    public int? BuyQuantity { get; set; }

    public int? FreeQuantity { get; set; }

    public int? MinQuantity { get; set; }

    public decimal? DiscountPercent { get; set; }

    public DateTime ValidToUtc { get; set; }
}
