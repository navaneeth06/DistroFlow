using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Payments;

namespace DistroFlow.Application.Interfaces.Services;

public interface IPaymentService
{
    Task<PagedResult<PaymentResponse>> ListAsync(PaymentListRequest request, CancellationToken cancellationToken = default);

    Task<Result<PaymentResponse>> RecordAsync(RecordPaymentRequest request, CancellationToken cancellationToken = default);
}
