using DistroFlow.Application.Common;
using DistroFlow.Domain.Entities;

namespace DistroFlow.Application.Interfaces.Repositories;

public interface IOrderRepository
{
    void Add(Order order);

    // Newest first.
    Task<PagedResult<Order>> ListAsync(int page, int pageSize, CancellationToken cancellationToken = default);

    // What the retailer owes on orders not yet invoiced or cancelled.
    Task<decimal> SumOpenOrderTotalsAsync(Guid retailerId, CancellationToken cancellationToken = default);

    // With lines.
    Task<Order?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default);
}
