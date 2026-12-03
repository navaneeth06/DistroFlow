using DistroFlow.Api.Extensions;
using DistroFlow.Application.DTOs.Common;
using DistroFlow.Application.DTOs.Orders;
using DistroFlow.Application.Interfaces.Services;
using DistroFlow.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DistroFlow.Api.Controllers;

// Every employee can view orders; Administrators and Sales Staff place them.
[ApiController]
[Authorize]
[Route("api/v1/orders")]
public class OrdersController : ControllerBase
{
    private const string OrderTakers = EmployeeRoles.Administrator + "," + EmployeeRoles.SalesStaff;

    private readonly IOrderService _orderService;

    public OrdersController(IOrderService orderService)
    {
        _orderService = orderService;
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] PageRequest request, CancellationToken cancellationToken) =>
        Ok(await _orderService.ListAsync(request, cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await _orderService.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Roles = OrderTakers)]
    public async Task<IActionResult> Place(
        [FromBody] PlaceOrderRequest request,
        CancellationToken cancellationToken) =>
        this.ToCreatedResult(await _orderService.PlaceAsync(request.RetailerId!.Value, request.Lines, cancellationToken));
}
