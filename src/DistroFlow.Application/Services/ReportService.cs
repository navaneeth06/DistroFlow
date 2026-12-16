using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Common;
using DistroFlow.Application.DTOs.Reports;
using DistroFlow.Application.Interfaces.Identity;
using DistroFlow.Application.Interfaces.Repositories;
using DistroFlow.Application.Interfaces.Services;
using DistroFlow.Domain.Entities;

namespace DistroFlow.Application.Services;

public class ReportService : IReportService
{
    private const int TrendDays = 30;
    private const int LowStockListed = 5;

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
        var timeZoneId = await TimeZoneIdAsync(cancellationToken);

        var from = request.From!.Value;
        var to = request.To!.Value;

        // "To" is included, so the range ends at the start of the next day.
        var rows = await _reportRepository.ListSalesByProductAsync(
            LocalDays.StartUtc(from, timeZoneId),
            LocalDays.StartUtc(to.AddDays(1), timeZoneId),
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

    public async Task<WorkSummaryResponse> WorkSummaryAsync(CancellationToken cancellationToken = default)
    {
        var counts = await _reportRepository.GetWorkCountsAsync(Product.LowStockAt, cancellationToken);
        var lowStock = await _reportRepository.ListLowStockAsync(Product.LowStockAt, LowStockListed, cancellationToken);

        return new WorkSummaryResponse
        {
            AwaitingApproval = counts.AwaitingApproval,
            AwaitingDispatch = counts.AwaitingDispatch,
            LowStock = counts.LowStock,
            LowStockAt = Product.LowStockAt,
            LowStockProducts = lowStock
                .Select(p => new LowStockProductResponse { ProductId = p.ProductId, Sku = p.Sku, Name = p.Name, Available = p.Available })
                .ToList()
        };
    }

    public async Task<MoneySummaryResponse> MoneySummaryAsync(CancellationToken cancellationToken = default)
    {
        var utcNow = DateTime.UtcNow;
        var timeZoneId = await TimeZoneIdAsync(cancellationToken);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(utcNow, timeZoneId));
        var firstOfMonth = new DateOnly(today.Year, today.Month, 1);

        var balances = await _reportRepository.ListAllBalancesAsync(utcNow, cancellationToken);
        var sales = await _reportRepository.SumInvoicedAsync(
            LocalDays.StartUtc(firstOfMonth, timeZoneId),
            LocalDays.StartUtc(firstOfMonth.AddMonths(1), timeZoneId),
            cancellationToken);

        return new MoneySummaryResponse
        {
            Outstanding = balances.Sum(b => b.Outstanding),
            Overdue = balances.Sum(b => b.Overdue),
            SalesThisMonth = sales
        };
    }

    public async Task<IReadOnlyList<DailySalesResponse>> SalesTrendAsync(CancellationToken cancellationToken = default)
    {
        var timeZoneId = await TimeZoneIdAsync(cancellationToken);
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, timeZone));
        var firstDay = today.AddDays(1 - TrendDays);

        var invoices = await _reportRepository.ListInvoicedAsync(
            LocalDays.StartUtc(firstDay, timeZoneId),
            LocalDays.StartUtc(today.AddDays(1), timeZoneId),
            cancellationToken);

        // Grouped here rather than in SQL: the day depends on the distributor's time zone.
        var byDay = invoices
            .GroupBy(i => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(i.IssuedAtUtc, timeZone)))
            .ToDictionary(g => g.Key, g => g.Sum(i => i.Amount));

        // Every day in the range, so days without sales show as zero.
        return Enumerable.Range(0, TrendDays)
            .Select(offset => firstDay.AddDays(offset))
            .Select(day => new DailySalesResponse { Day = day, Amount = byDay.GetValueOrDefault(day) })
            .ToList();
    }

    private async Task<string> TimeZoneIdAsync(CancellationToken cancellationToken)
    {
        var tenantId = _currentTenant.RequireTenantId();
        var tenant = await _tenantRepository.GetByIdReadOnlyAsync(tenantId, cancellationToken)
            ?? throw new InvalidOperationException($"Tenant {tenantId} not found.");
        return tenant.TimeZoneId;
    }
}
