using DistroFlow.Api.Extensions;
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
}
