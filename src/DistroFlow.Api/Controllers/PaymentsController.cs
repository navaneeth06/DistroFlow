using DistroFlow.Api.Extensions;
using DistroFlow.Application.DTOs.Payments;
using DistroFlow.Application.Interfaces.Services;
using DistroFlow.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DistroFlow.Api.Controllers;

// Every employee can view payments; Administrators and Accounts Staff record them.
[ApiController]
[Authorize]
[Route("api/v1/payments")]
public class PaymentsController : ControllerBase
{
    private const string Accounts = EmployeeRoles.Administrator + "," + EmployeeRoles.AccountsStaff;

    private readonly IPaymentService _paymentService;

    public PaymentsController(IPaymentService paymentService)
    {
        _paymentService = paymentService;
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] PaymentListRequest request, CancellationToken cancellationToken) =>
        Ok(await _paymentService.ListAsync(request, cancellationToken));

    [HttpPost]
    [Authorize(Roles = Accounts)]
    public async Task<IActionResult> Record([FromBody] RecordPaymentRequest request, CancellationToken cancellationToken) =>
        this.ToCreatedResult(await _paymentService.RecordAsync(request, cancellationToken));
}
