namespace DistroFlow.Application.DTOs.Products;

// Filter options with how many products each would show, like "Lux (12)".
public class CatalogueFacetsResponse
{
    public IReadOnlyList<FacetCount> Brands { get; set; } = [];

    public IReadOnlyList<FacetCount> Categories { get; set; } = [];
}

public sealed record FacetCount(string Value, int Count);
