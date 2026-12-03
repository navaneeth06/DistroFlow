using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Common;
using DistroFlow.Application.DTOs.Retailers;

namespace DistroFlow.Application.Interfaces.Services;

public interface IRetailerService
{
    Task<PagedResult<RetailerResponse>> ListAsync(PageRequest request, CancellationToken cancellationToken = default);

    Task<Result<RetailerResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Result<RetailerResponse>> CreateAsync(RetailerRequest request, CancellationToken cancellationToken = default);

    Task<Result<RetailerResponse>> UpdateAsync(
        Guid id,
        RetailerRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<RetailerResponse>> SetCreditLimitAsync(
        Guid id,
        CreditLimitRequest request,
        CancellationToken cancellationToken = default);
}
