using DistroFlow.Api.Extensions;
using DistroFlow.Application.DTOs.Invoices;
using DistroFlow.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DistroFlow.Api.Controllers;

// Every employee can view invoices, like orders. Dispatching an order is what creates one.
[ApiController]
[Authorize]
[Route("api/v1/invoices")]
public class InvoicesController : ControllerBase
{
    private readonly IInvoiceService _invoiceService;

    public InvoicesController(IInvoiceService invoiceService)
    {
        _invoiceService = invoiceService;
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] InvoiceListRequest request, CancellationToken cancellationToken) =>
        Ok(await _invoiceService.ListAsync(request, cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await _invoiceService.GetByIdAsync(id, cancellationToken));
}
