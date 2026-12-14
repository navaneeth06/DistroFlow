using DistroFlow.Application.Interfaces.Services;
using DistroFlow.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DistroFlow.Api.Controllers;

// Separate endpoints so the role check stays on the attribute: money figures are for Administrators
// and Accounts Staff, the work counts for any employee (they can all see orders and products).
[ApiController]
[Authorize]
[Route("api/v1/dashboard")]
public class DashboardController : ControllerBase
{
    private readonly IReportService _reportService;

    public DashboardController(IReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpGet("work")]
    public async Task<IActionResult> Work(CancellationToken cancellationToken) =>
        Ok(await _reportService.WorkSummaryAsync(cancellationToken));

    [HttpGet("money")]
    [Authorize(Roles = EmployeeRoles.Administrator + "," + EmployeeRoles.AccountsStaff)]
    public async Task<IActionResult> Money(CancellationToken cancellationToken) =>
        Ok(await _reportService.MoneySummaryAsync(cancellationToken));

    [HttpGet("sales-trend")]
    [Authorize(Roles = EmployeeRoles.Administrator + "," + EmployeeRoles.AccountsStaff)]
    public async Task<IActionResult> SalesTrend(CancellationToken cancellationToken) =>
        Ok(await _reportService.SalesTrendAsync(cancellationToken));
}
