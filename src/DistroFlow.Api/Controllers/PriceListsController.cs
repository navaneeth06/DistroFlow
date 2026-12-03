using DistroFlow.Api.Extensions;
using DistroFlow.Application.DTOs.Common;
using DistroFlow.Application.DTOs.PriceLists;
using DistroFlow.Application.Interfaces.Services;
using DistroFlow.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DistroFlow.Api.Controllers;

// Every employee can view prices; only an Administrator changes them.
[ApiController]
[Authorize]
[Route("api/v1/price-lists")]
public class PriceListsController : ControllerBase
{
    private readonly IPriceListService _priceListService;

    public PriceListsController(IPriceListService priceListService)
    {
        _priceListService = priceListService;
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] PageRequest request, CancellationToken cancellationToken) =>
        Ok(await _priceListService.ListAsync(request, cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await _priceListService.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Roles = EmployeeRoles.Administrator)]
    public async Task<IActionResult> Create(
        [FromBody] PriceListRequest request,
        CancellationToken cancellationToken) =>
        this.ToCreatedResult(await _priceListService.CreateAsync(request, cancellationToken));

    [HttpPut("{id:guid}")]
    [Authorize(Roles = EmployeeRoles.Administrator)]
    public async Task<IActionResult> Rename(
        Guid id,
        [FromBody] PriceListRequest request,
        CancellationToken cancellationToken) =>
        this.ToActionResult(await _priceListService.RenameAsync(id, request, cancellationToken));

    [HttpPut("{id:guid}/items/{productId:guid}")]
    [Authorize(Roles = EmployeeRoles.Administrator)]
    public async Task<IActionResult> SetPrice(
        Guid id,
        Guid productId,
        [FromBody] SetPriceRequest request,
        CancellationToken cancellationToken) =>
        this.ToActionResult(await _priceListService.SetPriceAsync(id, productId, request, cancellationToken));

    [HttpDelete("{id:guid}/items/{productId:guid}")]
    [Authorize(Roles = EmployeeRoles.Administrator)]
    public async Task<IActionResult> RemovePrice(Guid id, Guid productId, CancellationToken cancellationToken) =>
        this.ToActionResult(await _priceListService.RemovePriceAsync(id, productId, cancellationToken));
}
