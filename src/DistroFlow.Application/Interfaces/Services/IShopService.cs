using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Common;
using DistroFlow.Application.DTOs.Orders;
using DistroFlow.Application.DTOs.Products;
using DistroFlow.Application.DTOs.Shop;

namespace DistroFlow.Application.Interfaces.Services;

// What a retailer can do through their ordering link.
public interface IShopService
{
    Task<Result<ShopSessionResponse>> StartSessionAsync(
        StartShopSessionRequest request,
        CancellationToken cancellationToken = default);

    // The retailer's price list: active products only, with the offers running now.
    Task<Result<PagedResult<ShopProductResponse>>> ListProductsAsync(
        Guid retailerId,
        CatalogueRequest request,
        CancellationToken cancellationToken = default);

    // Counted over the same products the retailer can see, never the whole catalogue.
    Task<Result<CatalogueFacetsResponse>> GetFacetsAsync(
        Guid retailerId,
        CatalogueRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<OrderDetailsResponse>> PlaceOrderAsync(
        Guid retailerId,
        OrderLinesRequest request,
        CancellationToken cancellationToken = default);
}
