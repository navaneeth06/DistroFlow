namespace DistroFlow.Application.DTOs.Shop;

public class ShopSessionResponse
{
    public string AccessToken { get; set; } = string.Empty;

    public string TokenType { get; set; } = "Bearer";

    public DateTime ExpiresAtUtc { get; set; }

    public Guid RetailerId { get; set; }

    public string RetailerName { get; set; } = string.Empty;

    public string DistributorName { get; set; } = string.Empty;

    public string? DistributorLogoUrl { get; set; }
}
