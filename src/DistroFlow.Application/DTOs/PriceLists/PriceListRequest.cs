using System.ComponentModel.DataAnnotations;

namespace DistroFlow.Application.DTOs.PriceLists;

// Used for both create and rename.
public class PriceListRequest
{
    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;
}
