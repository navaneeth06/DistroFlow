using System.ComponentModel.DataAnnotations;
using DistroFlow.Domain.Constants;

namespace DistroFlow.Application.DTOs.Products;

// Used for both create and update.
public class ProductRequest
{
    [Required]
    [StringLength(50)]
    [RegularExpression(@"^[A-Za-z0-9-]+$", ErrorMessage = "SKU may contain only letters, digits and '-'.")]
    public string Sku { get; set; } = string.Empty;

    [Required]
    [StringLength(200, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    [StringLength(100)]
    public string? Brand { get; set; }

    [StringLength(100)]
    public string? Category { get; set; }

    [Required]
    [AllowedValues(ProductUnits.Piece, ProductUnits.Box, ProductUnits.Kilogram, ProductUnits.Litre)]
    public string Unit { get; set; } = string.Empty;
}
