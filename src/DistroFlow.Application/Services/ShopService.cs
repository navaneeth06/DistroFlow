using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Common;
using DistroFlow.Application.DTOs.Orders;
using DistroFlow.Application.DTOs.Products;
using DistroFlow.Application.DTOs.Shop;
using DistroFlow.Application.Errors;
using DistroFlow.Application.Interfaces.Identity;
using DistroFlow.Application.Interfaces.Repositories;
using DistroFlow.Application.Interfaces.Services;
using DistroFlow.Application.Interfaces.Storage;

namespace DistroFlow.Application.Services;

public class ShopService : IShopService
{
    private readonly IRetailerRepository _retailerRepository;
    private readonly ITenantRepository _tenantRepository;
    private readonly IPriceListRepository _priceListRepository;
    private readonly ISchemeRepository _schemeRepository;
    private readonly IOrderService _orderService;
    private readonly ITokenService _tokenService;
    private readonly IFileStorage _fileStorage;

    public ShopService(
        IRetailerRepository retailerRepository,
        ITenantRepository tenantRepository,
        IPriceListRepository priceListRepository,
        ISchemeRepository schemeRepository,
        IOrderService orderService,
        ITokenService tokenService,
        IFileStorage fileStorage)
    {
        _retailerRepository = retailerRepository;
        _tenantRepository = tenantRepository;
        _priceListRepository = priceListRepository;
        _schemeRepository = schemeRepository;
        _orderService = orderService;
        _tokenService = tokenService;
        _fileStorage = fileStorage;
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
            RetailerId = retailer.Id,
            RetailerName = retailer.Name,
            DistributorName = tenant.Name,
            DistributorLogoUrl = tenant.LogoKey is null ? null : _fileStorage.GetUrl(tenant.LogoKey)
        };
    }

    public async Task<Result<CatalogueFacetsResponse>> GetFacetsAsync(
        Guid retailerId,
        CatalogueRequest request,
        CancellationToken cancellationToken = default)
    {
        var retailer = await _retailerRepository.GetByIdReadOnlyAsync(retailerId, cancellationToken);
        if (retailer is null)
            return ShopErrors.RetailerNotFound;

        return await _priceListRepository.GetActiveFacetsAsync(retailer.PriceListId, request.ToFilter(), cancellationToken);
    }

    public async Task<Result<PagedResult<ShopProductResponse>>> ListProductsAsync(
        Guid retailerId,
        CatalogueRequest request,
        CancellationToken cancellationToken = default)
    {
        var retailer = await _retailerRepository.GetByIdReadOnlyAsync(retailerId, cancellationToken);
        if (retailer is null)
            return ShopErrors.RetailerNotFound;

        var items = await _priceListRepository.ListActiveItemsAsync(
            retailer.PriceListId, request.ToFilter(), request.Page, request.PageSize, cancellationToken);

        // Offers only for the products on this page.
        var schemes = await _schemeRepository.ListValidForProductsAsync(
            items.Items.Select(i => i.ProductId).ToList(), DateTime.UtcNow, cancellationToken);
        var offersByProduct = schemes.ToLookup(s => s.ProductId);

        return items.Map(i => new ShopProductResponse
            {
                ProductId = i.ProductId,
                Sku = i.Product.Sku,
                Name = i.Product.Name,
                Description = i.Product.Description,
                Unit = i.Product.Unit,
                Brand = i.Product.Brand,
                Category = i.Product.Category,
                ImageUrl = i.Product.ImageKey is null ? null : _fileStorage.GetUrl(i.Product.ImageKey),
                Price = i.Price,
                Offers = offersByProduct[i.ProductId]
                    .Select(s => new ShopOfferResponse
                    {
                        Name = s.Name,
                        Type = s.Type,
                        BuyQuantity = s.BuyQuantity,
                        FreeQuantity = s.FreeQuantity,
                        MinQuantity = s.MinQuantity,
                        DiscountPercent = s.DiscountPercent,
                        ValidToUtc = s.ValidToUtc
                    })
                    .ToList()
            });
    }

    // Same path as an employee order: same prices, schemes, credit check and numbering.
    public Task<Result<OrderDetailsResponse>> PlaceOrderAsync(
        Guid retailerId,
        OrderLinesRequest request,
        CancellationToken cancellationToken = default) =>
        _orderService.PlaceAsync(retailerId, request.Lines, cancellationToken);
}
