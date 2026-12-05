using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Common;
using DistroFlow.Application.DTOs.Reports;
using DistroFlow.Application.Interfaces.Identity;
using DistroFlow.Application.Interfaces.Repositories;
using DistroFlow.Application.Interfaces.Services;

namespace DistroFlow.Application.Services;

public class ReportService : IReportService
{
    private readonly IReportRepository _reportRepository;
    private readonly ITenantRepository _tenantRepository;
    private readonly ICurrentTenant _currentTenant;

    public ReportService(IReportRepository reportRepository, ITenantRepository tenantRepository, ICurrentTenant currentTenant)
    {
        _reportRepository = reportRepository;
        _tenantRepository = tenantRepository;
        _currentTenant = currentTenant;
    }

    public async Task<PagedResult<OutstandingReportRow>> OutstandingAsync(
        PageRequest request,
        CancellationToken cancellationToken = default)
    {
        var rows = await _reportRepository.ListBalancesAsync(DateTime.UtcNow, request.Page, request.PageSize, cancellationToken);

        return rows.Map(row => new OutstandingReportRow
        {
            RetailerId = row.RetailerId,
            Code = row.Code,
            Name = row.Name,
            UnbilledOrders = row.Balance.UnbilledOrders,
            Invoiced = row.Balance.Invoiced,
            Paid = row.Balance.Paid,
            Outstanding = row.Balance.Outstanding,
            Overdue = row.Balance.Overdue,
            CreditLimit = row.CreditLimit,
            AvailableCredit = row.CreditLimit - row.Balance.Outstanding
        });
    }

    public async Task<SalesReportResponse> SalesByProductAsync(
        SalesReportRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = _currentTenant.RequireTenantId();
        var tenant = await _tenantRepository.GetByIdReadOnlyAsync(tenantId, cancellationToken)
            ?? throw new InvalidOperationException($"Tenant {tenantId} not found.");

        var from = request.From!.Value;
        var to = request.To!.Value;

        // "To" is included, so the range ends at the start of the next day.
        var rows = await _reportRepository.ListSalesByProductAsync(
            LocalDays.StartUtc(from, tenant.TimeZoneId),
            LocalDays.StartUtc(to.AddDays(1), tenant.TimeZoneId),
            cancellationToken);

        return new SalesReportResponse
        {
            From = from,
            To = to,
            Rows = rows.Select(r => new SalesReportRow
            {
                ProductId = r.ProductId,
                Sku = r.Sku,
                ProductName = r.ProductName,
                Quantity = r.Quantity,
                FreeQuantity = r.FreeQuantity,
                Revenue = r.Revenue
            }).ToList()
        };
    }
}

