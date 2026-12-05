using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Products;
using DistroFlow.Domain.Entities;

namespace DistroFlow.Application.Interfaces.Repositories;

public interface IProductRepository
{
    void Add(Product product);

    Task<PagedResult<Product>> ListAsync(
        ProductFilter filter,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<CatalogueFacetsResponse> GetFacetsAsync(ProductFilter filter, CancellationToken cancellationToken = default);

    // Tracked, for changes saved with IUnitOfWork.
    Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    // SELECT ... FOR UPDATE on the product row, held until the transaction ends.
    Task LockForUpdateAsync(Guid tenantId, Guid productId, CancellationToken cancellationToken = default);

    Task<Product?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default);

    Task<List<Product>> GetByIdsReadOnlyAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default);
}
