using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Shop;

namespace DistroFlow.Application.Interfaces.Services;

// What a retailer can do through their ordering link.
public interface IShopService
{
    Task<Result<ShopSessionResponse>> StartSessionAsync(
        StartShopSessionRequest request,
        CancellationToken cancellationToken = default);
}
