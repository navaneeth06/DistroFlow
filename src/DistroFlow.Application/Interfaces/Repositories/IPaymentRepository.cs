using DistroFlow.Application.Common;
using DistroFlow.Domain.Entities;

namespace DistroFlow.Application.Interfaces.Repositories;

public interface IPaymentRepository
{
    void Add(Payment payment);

    // Newest first, optionally for one retailer.
    Task<PagedResult<Payment>> ListAsync(Guid? retailerId, int page, int pageSize, CancellationToken cancellationToken = default);
}
