using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Products;
using DistroFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DistroFlow.Infrastructure.Persistence;

// The catalogue filter rules in one place, shared by the staff product list and the retailer shop.
public static class ProductQueries
{
    public static IQueryable<Product> Matching(this IQueryable<Product> products, ProductFilter filter) =>
        products.Searching(filter.Search).OfBrand(filter.Brand).InCategory(filter.Category);

    // Each list of counts ignores its own filter, so after picking one brand the others still show.
    public static async Task<CatalogueFacetsResponse> ToFacetsAsync(
        this IQueryable<Product> products,
        ProductFilter filter,
        CancellationToken cancellationToken = default)
    {
        var searched = products.Searching(filter.Search);

        var brands = await searched.InCategory(filter.Category)
            .Where(p => p.Brand != null)
            .GroupBy(p => p.Brand!)
            .OrderBy(g => g.Key)
            .Select(g => new FacetCount(g.Key, g.Count()))
            .ToListAsync(cancellationToken);

        var categories = await searched.OfBrand(filter.Brand)
            .Where(p => p.Category != null)
            .GroupBy(p => p.Category!)
            .OrderBy(g => g.Key)
            .Select(g => new FacetCount(g.Key, g.Count()))
            .ToListAsync(cancellationToken);

        return new CatalogueFacetsResponse { Brands = brands, Categories = categories };
    }

    private static IQueryable<Product> Searching(this IQueryable<Product> products, string? search)
    {
        if (search is null)
            return products;

        var pattern = SearchPattern.Contains(search);
        return products.Where(p =>
            EF.Functions.ILike(p.Name, pattern, SearchPattern.EscapeCharacter) ||
            EF.Functions.ILike(p.Sku, pattern, SearchPattern.EscapeCharacter));
    }

    private static IQueryable<Product> OfBrand(this IQueryable<Product> products, string? brand) =>
        brand is null ? products : products.Where(p => p.Brand == brand);

    private static IQueryable<Product> InCategory(this IQueryable<Product> products, string? category) =>
        category is null ? products : products.Where(p => p.Category == category);
}
