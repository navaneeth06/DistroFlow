using DistroFlow.Application.Common;
using DistroFlow.Domain.Billing;
using DistroFlow.Domain.Entities;

namespace DistroFlow.Application.Interfaces.Repositories;

public interface IRetailerRepository
{
    void Add(Retailer retailer);

    Task<PagedResult<Retailer>> ListAsync(
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    // Tracked, for changes saved with IUnitOfWork.
    Task<Retailer?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Retailer?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default);

    // Across all distributors: the caller has a link, not a tenant yet.
    Task<Retailer?> FindByOrderLinkHashAsync(string tokenHash, CancellationToken cancellationToken = default);

    // Sums of the retailer's open orders, invoices and payments; the rules live in RetailerBalance.
    Task<RetailerBalance> GetBalanceAsync(Guid retailerId, DateTime utcNow, CancellationToken cancellationToken = default);

    // SELECT ... FOR UPDATE on the retailer row, held until the transaction ends.
    Task LockForUpdateAsync(Guid tenantId, Guid retailerId, CancellationToken cancellationToken = default);
}
