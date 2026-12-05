using DistroFlow.Application.Common;
using DistroFlow.Domain.Entities;

namespace DistroFlow.Application.Interfaces.Repositories;

public interface IOrderRepository
{
    void Add(Order order);

    // Newest first.
    Task<PagedResult<Order>> ListAsync(int page, int pageSize, CancellationToken cancellationToken = default);

    // What the retailer owes: every order that isn't cancelled. Payments reduce this in step 8.
    Task<decimal> SumOpenOrderTotalsAsync(Guid retailerId, CancellationToken cancellationToken = default);

    // Tracked, with lines.
    Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    // With lines.
    Task<Order?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default);
}
