using DistroFlow.Api.Extensions;
using DistroFlow.Application.DTOs.Common;
using DistroFlow.Application.DTOs.Orders;
using DistroFlow.Application.Interfaces.Services;
using DistroFlow.Domain.Constants;
using DistroFlow.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DistroFlow.Api.Controllers;

// Every employee can view orders. Each step of the lifecycle belongs to the role that does it.
[ApiController]
[Authorize]
[Route("api/v1/orders")]
public class OrdersController : ControllerBase
{
    private const string OrderTakers = EmployeeRoles.Administrator + "," + EmployeeRoles.SalesStaff;
    private const string Approvers = EmployeeRoles.Administrator + "," + EmployeeRoles.Approver;
    private const string Dispatchers = EmployeeRoles.Administrator + "," + EmployeeRoles.DispatchStaff;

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

    [HttpPost("{id:guid}/approve")]
    [Authorize(Roles = Approvers)]
    public async Task<IActionResult> Approve(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await _orderService.MoveAsync(id, OrderStatus.Approved, cancellationToken));

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Roles = Approvers)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await _orderService.MoveAsync(id, OrderStatus.Cancelled, cancellationToken));

    [HttpPost("{id:guid}/dispatch")]
    [Authorize(Roles = Dispatchers)]
    public async Task<IActionResult> Dispatch(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await _orderService.MoveAsync(id, OrderStatus.Dispatched, cancellationToken));

    [HttpPost("{id:guid}/deliver")]
    [Authorize(Roles = Dispatchers)]
    public async Task<IActionResult> Deliver(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await _orderService.MoveAsync(id, OrderStatus.Delivered, cancellationToken));
}
