using DistroFlow.Application.Common;
using DistroFlow.Domain.Entities;

namespace DistroFlow.Application.Interfaces.Repositories;

public interface ISchemeRepository
{
    void Add(Scheme scheme);

    Task<PagedResult<Scheme>> ListAsync(int page, int pageSize, CancellationToken cancellationToken = default);

    // Tracked, for changes saved with IUnitOfWork.
    Task<Scheme?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Scheme?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default);

    Task<List<Scheme>> ListValidForProductsAsync(
        IReadOnlyCollection<Guid> productIds,
        DateTime utcNow,
        CancellationToken cancellationToken = default);
}
