using DistroFlow.Application.DTOs.Common;
using DistroFlow.Application.DTOs.Reports;
using DistroFlow.Application.Interfaces.Services;
using DistroFlow.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DistroFlow.Api.Controllers;

// Money figures for the whole distributor, so only Administrators and Accounts Staff.
[ApiController]
[Authorize(Roles = EmployeeRoles.Administrator + "," + EmployeeRoles.AccountsStaff)]
[Route("api/v1/reports")]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpGet("outstanding")]
    public async Task<IActionResult> Outstanding([FromQuery] PageRequest request, CancellationToken cancellationToken) =>
        Ok(await _reportService.OutstandingAsync(request, cancellationToken));

    [HttpGet("sales")]
    public async Task<IActionResult> Sales([FromQuery] SalesReportRequest request, CancellationToken cancellationToken) =>
        Ok(await _reportService.SalesByProductAsync(request, cancellationToken));
}
