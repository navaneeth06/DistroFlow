using DistroFlow.Api.Extensions;
using DistroFlow.Application.Common;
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
    public async Task<IActionResult> List([FromQuery] CatalogueRequest request, CancellationToken cancellationToken) =>
        Ok(await _productService.ListAsync(request, cancellationToken));

    [HttpGet("facets")]
    public async Task<IActionResult> Facets([FromQuery] CatalogueRequest request, CancellationToken cancellationToken) =>
        Ok(await _productService.GetFacetsAsync(request, cancellationToken));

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

    [HttpPut("{id:guid}/stock")]
    [Authorize(Roles = EmployeeRoles.Administrator)]
    public async Task<IActionResult> SetStock(
        Guid id,
        [FromBody] SetStockRequest request,
        CancellationToken cancellationToken) =>
        this.ToActionResult(await _productService.SetStockAsync(id, request, cancellationToken));

    // Multipart form with a "file" field. The size limit stops a huge body before it is buffered.
    [HttpPut("{id:guid}/image")]
    [Authorize(Roles = EmployeeRoles.Administrator)]
    [RequestSizeLimit(2 * ImageFiles.MaxBytes)]
    public async Task<IActionResult> UploadImage(Guid id, IFormFile? file, CancellationToken cancellationToken) =>
        this.ToActionResult(await _productService.SetImageAsync(id, await file.ReadBytesAsync(cancellationToken), cancellationToken));

    [HttpDelete("{id:guid}/image")]
    [Authorize(Roles = EmployeeRoles.Administrator)]
    public async Task<IActionResult> RemoveImage(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await _productService.RemoveImageAsync(id, cancellationToken));
}
