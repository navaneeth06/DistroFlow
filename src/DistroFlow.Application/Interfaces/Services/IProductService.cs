using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Common;
using DistroFlow.Application.DTOs.Products;

namespace DistroFlow.Application.Interfaces.Services;

public interface IProductService
{
    Task<PagedResult<ProductResponse>> ListAsync(CatalogueRequest request, CancellationToken cancellationToken = default);

    Task<CatalogueFacetsResponse> GetFacetsAsync(CatalogueRequest request, CancellationToken cancellationToken = default);

    Task<Result<ProductResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Result<ProductResponse>> CreateAsync(ProductRequest request, CancellationToken cancellationToken = default);

    // Safe to repeat: activating an active product changes nothing.
    Task<Result<ProductResponse>> SetActiveAsync(
        Guid id,
        bool isActive,
        CancellationToken cancellationToken = default);

    Task<Result<ProductResponse>> UpdateAsync(
        Guid id,
        ProductRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<ProductResponse>> SetStockAsync(
        Guid id,
        SetStockRequest request,
        CancellationToken cancellationToken = default);

    // Replaces any existing image.
    Task<Result<ProductResponse>> SetImageAsync(Guid id, byte[] content, CancellationToken cancellationToken = default);

    Task<Result<ProductResponse>> RemoveImageAsync(Guid id, CancellationToken cancellationToken = default);
}
