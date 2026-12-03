using DistroFlow.Application.Common;
using DistroFlow.Domain.Entities;

namespace DistroFlow.Application.Interfaces.Repositories;

public interface IRetailerRepository
{
    void Add(Retailer retailer);

    Task<PagedResult<Retailer>> ListAsync(int page, int pageSize, CancellationToken cancellationToken = default);

    // Tracked, for changes saved with IUnitOfWork.
    Task<Retailer?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Retailer?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default);

    // SELECT ... FOR UPDATE on the retailer row, held until the transaction ends.
    Task LockForUpdateAsync(Guid tenantId, Guid retailerId, CancellationToken cancellationToken = default);
}
