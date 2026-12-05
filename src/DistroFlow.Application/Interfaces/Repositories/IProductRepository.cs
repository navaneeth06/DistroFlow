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

    // One atomic UPDATE: reserves only if enough is available, so concurrent orders can't oversell.
    // False when there isn't enough stock.
    Task<bool> TryReserveStockAsync(Guid productId, int quantity, CancellationToken cancellationToken = default);

    // A cancelled order gives its units back.
    Task ReleaseStockAsync(Guid productId, int quantity, CancellationToken cancellationToken = default);

    // Dispatched goods leave the warehouse: on hand and reserved both drop.
    Task DeductStockAsync(Guid productId, int quantity, CancellationToken cancellationToken = default);

    // SELECT ... FOR UPDATE on the product row, held until the transaction ends.
    Task LockForUpdateAsync(Guid tenantId, Guid productId, CancellationToken cancellationToken = default);

    Task<Product?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default);

    Task<List<Product>> GetByIdsReadOnlyAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default);
}
