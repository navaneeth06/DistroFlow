using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Common;
using DistroFlow.Application.DTOs.Orders;
using DistroFlow.Domain.Entities;

namespace DistroFlow.Application.Interfaces.Services;

public interface IOrderService
{
    Task<PagedResult<OrderResponse>> ListAsync(PageRequest request, CancellationToken cancellationToken = default);

    Task<Result<OrderDetailsResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    // Used by employees and by retailers through their link, so both get the same pricing and credit check.
    Task<Result<OrderDetailsResponse>> PlaceAsync(
        Guid retailerId,
        IReadOnlyList<PlaceOrderLineRequest> lines,
        CancellationToken cancellationToken = default);

    Task<Result<OrderDetailsResponse>> MoveAsync(Guid id, OrderStatus next, CancellationToken cancellationToken = default);
}
