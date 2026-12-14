using System.ComponentModel.DataAnnotations;

namespace DistroFlow.Application.DTOs.Products;

public class SetStockRequest
{
    [Required]
    [Range(0, 10_000_000)]
    public int? StockOnHand { get; set; }
}
