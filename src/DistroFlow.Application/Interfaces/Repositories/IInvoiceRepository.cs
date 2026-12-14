using DistroFlow.Application.Common;
using DistroFlow.Domain.Entities;

namespace DistroFlow.Application.Interfaces.Repositories;

public interface IInvoiceRepository
{
    void Add(Invoice invoice);

    // Newest first, optionally for one retailer.
    Task<PagedResult<Invoice>> ListAsync(Guid? retailerId, int page, int pageSize, CancellationToken cancellationToken = default);

    Task<Invoice?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default);
}
