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

    // With items and their products, for display.
    Task<PriceList?> GetDetailsAsync(Guid id, CancellationToken cancellationToken = default);
}
