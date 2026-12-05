using DistroFlow.Api.Extensions;
using DistroFlow.Application.DTOs.Products;
using DistroFlow.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DistroFlow.Api.Controllers;

// What one retailer sees in their shop, for staff taking an order on their behalf.
// Same service as the shop, so staff and retailer always get the same prices and offers.
[ApiController]
[Authorize]
[Route("api/v1/retailers/{retailerId:guid}/catalogue")]
public class RetailerCatalogueController : ControllerBase
{
    private readonly IShopService _shopService;

    public RetailerCatalogueController(IShopService shopService)
    {
        _shopService = shopService;
    }

    [HttpGet]
    public async Task<IActionResult> List(
        Guid retailerId,
        [FromQuery] CatalogueRequest request,
        CancellationToken cancellationToken) =>
        this.ToActionResult(await _shopService.ListProductsAsync(retailerId, request, cancellationToken));

    [HttpGet("facets")]
    public async Task<IActionResult> Facets(
        Guid retailerId,
        [FromQuery] CatalogueRequest request,
        CancellationToken cancellationToken) =>
        this.ToActionResult(await _shopService.GetFacetsAsync(retailerId, request, cancellationToken));
}
