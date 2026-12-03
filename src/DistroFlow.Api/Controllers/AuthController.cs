using DistroFlow.Api.Extensions;
using DistroFlow.Api.RateLimiting;
using DistroFlow.Application.DTOs.Auth;
using DistroFlow.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DistroFlow.Api.Controllers;

[ApiController]
[AllowAnonymous]
[EnableRateLimiting(AuthRateLimitOptions.PolicyName)]
[Route("api/v1/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(
        [FromBody] RegisterDistributorRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.RegisterDistributorAsync(request, cancellationToken);
        return this.ToCreatedResult(result);
    }

    // Called by an invited employee from the emailed link, so they are not logged in yet.
    [HttpPost("set-password")]
    public async Task<IActionResult> SetPassword(
        [FromBody] SetPasswordRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.SetPasswordAsync(request, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.LoginAsync(request, cancellationToken);
        return this.ToActionResult(result);
    }
}
