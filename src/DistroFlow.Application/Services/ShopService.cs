using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Shop;
using DistroFlow.Application.Errors;
using DistroFlow.Application.Interfaces.Identity;
using DistroFlow.Application.Interfaces.Repositories;
using DistroFlow.Application.Interfaces.Services;

namespace DistroFlow.Application.Services;

public class ShopService : IShopService
{
    private readonly IRetailerRepository _retailerRepository;
    private readonly ITenantRepository _tenantRepository;
    private readonly ITokenService _tokenService;

    public ShopService(
        IRetailerRepository retailerRepository,
        ITenantRepository tenantRepository,
        ITokenService tokenService)
    {
        _retailerRepository = retailerRepository;
        _tenantRepository = tenantRepository;
        _tokenService = tokenService;
    }

    // Swaps the link's token for a short-lived JWT. From then on the tenant comes from the JWT, as everywhere else.
    public async Task<Result<ShopSessionResponse>> StartSessionAsync(
        StartShopSessionRequest request,
        CancellationToken cancellationToken = default)
    {
        var hash = OrderLinkTokens.Hash(request.Token.Trim());

        var retailer = await _retailerRepository.FindByOrderLinkHashAsync(hash, cancellationToken);
        if (retailer is null)
            return ShopErrors.InvalidLink;

        var tenant = await _tenantRepository.GetByIdReadOnlyAsync(retailer.TenantId, cancellationToken);
        if (tenant is null || !tenant.IsActive)
            return ShopErrors.InvalidLink;

        var token = _tokenService.CreateRetailerToken(retailer.TenantId, retailer.Id);

        return new ShopSessionResponse
        {
            AccessToken = token.Token,
            ExpiresAtUtc = token.ExpiresAtUtc,
            RetailerName = retailer.Name,
            DistributorName = tenant.Name
        };
    }
}
