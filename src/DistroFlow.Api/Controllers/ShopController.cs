using DistroFlow.Api.Authorization;
using DistroFlow.Api.Extensions;
using DistroFlow.Api.RateLimiting;
using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Orders;
using DistroFlow.Application.DTOs.Products;
using DistroFlow.Application.DTOs.Shop;
using DistroFlow.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DistroFlow.Api.Controllers;

// Used by retailers through their ordering link, not by employees.
[ApiController]
[Authorize(Policy = AuthPolicies.Retailer)]
[Route("api/v1/shop")]
public class ShopController : ControllerBase
{
    private readonly IShopService _shopService;

    public ShopController(IShopService shopService)
    {
        _shopService = shopService;
    }

    // Anyone holding the link may call this; rate limited like login against token guessing.
    [HttpPost("session")]
    [AllowAnonymous]
    [EnableRateLimiting(AuthRateLimitOptions.PolicyName)]
    public async Task<IActionResult> StartSession(
        [FromBody] StartShopSessionRequest request,
        CancellationToken cancellationToken) =>
        this.ToActionResult(await _shopService.StartSessionAsync(request, cancellationToken));

    [HttpGet("products")]
    public async Task<IActionResult> ListProducts(
        [FromQuery] CatalogueRequest request,
        CancellationToken cancellationToken) =>
        this.ToActionResult(await _shopService.ListProductsAsync(RetailerId, request, cancellationToken));

    [HttpGet("facets")]
    public async Task<IActionResult> Facets(
        [FromQuery] CatalogueRequest request,
        CancellationToken cancellationToken) =>
        this.ToActionResult(await _shopService.GetFacetsAsync(RetailerId, request, cancellationToken));

    [HttpPost("orders")]
    public async Task<IActionResult> PlaceOrder(
        [FromBody] OrderLinesRequest request,
        CancellationToken cancellationToken) =>
        this.ToCreatedResult(await _shopService.PlaceOrderAsync(RetailerId, request, cancellationToken));

    // Only from the signed token, never the request, so a retailer can only ever order for themselves.
    private Guid RetailerId => Guid.Parse(User.FindFirst(AppClaimTypes.RetailerId)!.Value);
}
