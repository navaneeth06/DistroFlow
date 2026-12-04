using DistroFlow.Application.DTOs.Products;
using DistroFlow.Application.Common;
using DistroFlow.Domain.Entities;

namespace DistroFlow.Application.Interfaces.Repositories;

public interface IPriceListRepository
{
    void Add(PriceList priceList);

    Task<PagedResult<PriceList>> ListAsync(int page, int pageSize, CancellationToken cancellationToken = default);

    // Tracked, with items, for changes saved with IUnitOfWork.
    Task<PriceList?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default);

    // Product id -> price, for the given products that are on the list.
    Task<Dictionary<Guid, decimal>> GetPricesAsync(
        Guid priceListId,
        IReadOnlyCollection<Guid> productIds,
        CancellationToken cancellationToken = default);

    // With items and their products, for display.
    Task<PriceList?> GetDetailsAsync(Guid id, CancellationToken cancellationToken = default);

    // Priced, active products on one list, with Product loaded; filtered and paged in the database.
    Task<PagedResult<PriceListItem>> ListActiveItemsAsync(
        Guid priceListId,
        ProductFilter filter,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<CatalogueFacetsResponse> GetActiveFacetsAsync(
        Guid priceListId,
        ProductFilter filter,
        CancellationToken cancellationToken = default);
}
