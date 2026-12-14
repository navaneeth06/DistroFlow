using DistroFlow.Domain.Entities;

namespace DistroFlow.Application.Interfaces.Repositories;

public interface ITenantRepository
{
    void Add(Tenant tenant);

    Task<Tenant?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<Tenant?> GetByIdReadOnlyAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    // SELECT ... FOR UPDATE on the tenant row, held until the transaction ends.
    // Makes changes like "keep at least one administrator" run one at a time per tenant.
    Task LockForUpdateAsync(
        Guid tenantId,
        CancellationToken cancellationToken = default);

    // Atomically increments and returns the tenant's order counter. The row stays locked
    // until the transaction ends, and a rollback gives the number back, so there are no gaps.
    Task<int> NextOrderNumberAsync(
        Guid tenantId,
        CancellationToken cancellationToken = default);

    // Same, for the invoice counter.
    Task<int> NextInvoiceNumberAsync(
        Guid tenantId,
        CancellationToken cancellationToken = default);
}