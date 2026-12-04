using DistroFlow.Api.Extensions;
using DistroFlow.Application.DTOs.Common;
using DistroFlow.Application.DTOs.Products;
using DistroFlow.Application.Interfaces.Services;
using DistroFlow.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DistroFlow.Api.Controllers;

// Every employee can view the catalog; only an Administrator changes it.
[ApiController]
[Authorize]
[Route("api/v1/products")]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;

    public ProductsController(IProductService productService)
    {
        _productService = productService;
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] SearchPageRequest request, CancellationToken cancellationToken) =>
        Ok(await _productService.ListAsync(request, cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await _productService.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Roles = EmployeeRoles.Administrator)]
    public async Task<IActionResult> Create(
        [FromBody] ProductRequest request,
        CancellationToken cancellationToken) =>
        this.ToCreatedResult(await _productService.CreateAsync(request, cancellationToken));

    [HttpPut("{id:guid}")]
    [Authorize(Roles = EmployeeRoles.Administrator)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] ProductRequest request,
        CancellationToken cancellationToken) =>
        this.ToActionResult(await _productService.UpdateAsync(id, request, cancellationToken));

    [HttpPost("{id:guid}/activate")]
    [Authorize(Roles = EmployeeRoles.Administrator)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await _productService.SetActiveAsync(id, isActive: true, cancellationToken));

    [HttpPost("{id:guid}/deactivate")]
    [Authorize(Roles = EmployeeRoles.Administrator)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await _productService.SetActiveAsync(id, isActive: false, cancellationToken));
}
