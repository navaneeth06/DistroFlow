using DistroFlow.Api.Extensions;
using DistroFlow.Application.DTOs.Common;
using DistroFlow.Application.DTOs.Schemes;
using DistroFlow.Application.Interfaces.Services;
using DistroFlow.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DistroFlow.Api.Controllers;

// Every employee can view schemes; only an Administrator changes them.
[ApiController]
[Authorize]
[Route("api/v1/schemes")]
public class SchemesController : ControllerBase
{
    private readonly ISchemeService _schemeService;

    public SchemesController(ISchemeService schemeService)
    {
        _schemeService = schemeService;
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] PageRequest request, CancellationToken cancellationToken) =>
        Ok(await _schemeService.ListAsync(request, cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await _schemeService.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Roles = EmployeeRoles.Administrator)]
    public async Task<IActionResult> Create(
        [FromBody] SchemeRequest request,
        CancellationToken cancellationToken) =>
        this.ToCreatedResult(await _schemeService.CreateAsync(request, cancellationToken));

    [HttpPut("{id:guid}")]
    [Authorize(Roles = EmployeeRoles.Administrator)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] SchemeRequest request,
        CancellationToken cancellationToken) =>
        this.ToActionResult(await _schemeService.UpdateAsync(id, request, cancellationToken));
}
