using DistroFlow.Api.Extensions;
using DistroFlow.Application.DTOs.Common;
using DistroFlow.Application.DTOs.Retailers;
using DistroFlow.Application.Interfaces.Services;
using DistroFlow.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DistroFlow.Api.Controllers;

// Every employee can view retailers; Administrators and Sales Staff manage them.
[ApiController]
[Authorize]
[Route("api/v1/retailers")]
public class RetailersController : ControllerBase
{
    private const string Managers = EmployeeRoles.Administrator + "," + EmployeeRoles.SalesStaff;

    private readonly IRetailerService _retailerService;

    public RetailersController(IRetailerService retailerService)
    {
        _retailerService = retailerService;
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] PageRequest request, CancellationToken cancellationToken) =>
        Ok(await _retailerService.ListAsync(request, cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await _retailerService.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Roles = Managers)]
    public async Task<IActionResult> Create(
        [FromBody] RetailerRequest request,
        CancellationToken cancellationToken) =>
        this.ToCreatedResult(await _retailerService.CreateAsync(request, cancellationToken));

    [HttpPut("{id:guid}")]
    [Authorize(Roles = Managers)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] RetailerRequest request,
        CancellationToken cancellationToken) =>
        this.ToActionResult(await _retailerService.UpdateAsync(id, request, cancellationToken));
}
