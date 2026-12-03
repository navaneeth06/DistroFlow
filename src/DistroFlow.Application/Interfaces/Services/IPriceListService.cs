using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Common;
using DistroFlow.Application.DTOs.PriceLists;

namespace DistroFlow.Application.Interfaces.Services;

public interface IPriceListService
{
    Task<PagedResult<PriceListResponse>> ListAsync(PageRequest request, CancellationToken cancellationToken = default);

    Task<Result<PriceListDetailsResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Result<PriceListResponse>> CreateAsync(PriceListRequest request, CancellationToken cancellationToken = default);

    Task<Result<PriceListResponse>> RenameAsync(
        Guid id,
        PriceListRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<PriceListItemResponse>> SetPriceAsync(
        Guid id,
        Guid productId,
        SetPriceRequest request,
        CancellationToken cancellationToken = default);

    // Safe to repeat: removing a product that is not on the list changes nothing.
    Task<Result> RemovePriceAsync(Guid id, Guid productId, CancellationToken cancellationToken = default);
}
