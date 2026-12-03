using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Common;
using DistroFlow.Application.DTOs.Orders;

namespace DistroFlow.Application.Interfaces.Services;

public interface IOrderService
{
    Task<PagedResult<OrderResponse>> ListAsync(PageRequest request, CancellationToken cancellationToken = default);

    Task<Result<OrderDetailsResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Result<OrderDetailsResponse>> PlaceAsync(PlaceOrderRequest request, CancellationToken cancellationToken = default);
}
