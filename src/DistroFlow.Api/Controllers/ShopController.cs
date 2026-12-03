using DistroFlow.Api.Extensions;
using DistroFlow.Api.RateLimiting;
using DistroFlow.Application.DTOs.Shop;
using DistroFlow.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DistroFlow.Api.Controllers;

// Used by retailers through their ordering link, not by employees.
[ApiController]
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
}
