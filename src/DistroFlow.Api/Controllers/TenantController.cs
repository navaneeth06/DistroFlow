using DistroFlow.Api.Extensions;
using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Tenants;
using DistroFlow.Application.Interfaces.Services;
using DistroFlow.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DistroFlow.Api.Controllers;

// No id in the route: the tenant comes from the token, so a distributor can't address another one.
[ApiController]
[Authorize]
[Route("api/v1/tenant")]
public class TenantController : ControllerBase
{
    private readonly ITenantService _tenantService;

    public TenantController(ITenantService tenantService)
    {
        _tenantService = tenantService;
    }

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken) =>
        this.ToActionResult(await _tenantService.GetCurrentAsync(cancellationToken));

    [HttpPut]
    [Authorize(Roles = EmployeeRoles.Administrator)]
    public async Task<IActionResult> Update(
        [FromBody] UpdateTenantRequest request,
        CancellationToken cancellationToken) =>
        this.ToActionResult(await _tenantService.UpdateCurrentAsync(request, cancellationToken));

    // Multipart form with a "file" field, same rules as product images.
    [HttpPut("logo")]
    [Authorize(Roles = EmployeeRoles.Administrator)]
    [RequestSizeLimit(2 * ImageFiles.MaxBytes)]
    public async Task<IActionResult> UploadLogo(IFormFile? file, CancellationToken cancellationToken) =>
        this.ToActionResult(await _tenantService.SetLogoAsync(await file.ReadBytesAsync(cancellationToken), cancellationToken));

    [HttpDelete("logo")]
    [Authorize(Roles = EmployeeRoles.Administrator)]
    public async Task<IActionResult> RemoveLogo(CancellationToken cancellationToken) =>
        this.ToActionResult(await _tenantService.RemoveLogoAsync(cancellationToken));
}
