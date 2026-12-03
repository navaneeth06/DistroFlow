using System.ComponentModel.DataAnnotations;

namespace DistroFlow.Application.DTOs.Shop;

// The token is sent in the body, not the URL, so it never shows up in request logs.
public class StartShopSessionRequest
{
    [Required]
    [StringLength(100)]
    public string Token { get; set; } = string.Empty;
}
