using System.ComponentModel.DataAnnotations;
using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Common;

namespace DistroFlow.Application.DTOs.Products;

// ?search=soap&brand=Lux&category=Personal care&page=1. Facets read the same query and ignore paging.
public class CatalogueRequest : SearchPageRequest
{
    [StringLength(100)]
    public string? Brand { get; set; }

    [StringLength(100)]
    public string? Category { get; set; }

    public ProductFilter ToFilter() => new(Search.NullIfBlank(), Brand.NullIfBlank(), Category.NullIfBlank());
}
