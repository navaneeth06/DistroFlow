using DistroFlow.Application.Common;
using DistroFlow.Application.Interfaces.Repositories;
using DistroFlow.Domain.Billing;
using DistroFlow.Domain.Entities;
using DistroFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DistroFlow.Infrastructure.Repositories;

public class ReportRepository : IReportRepository
{
    private readonly AppDbContext _dbContext;

    public ReportRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PagedResult<RetailerBalanceRow>> ListBalancesAsync(
        DateTime utcNow,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        // One SQL query: a SUM subquery per column for each retailer. The tenant filter applies
        // to every table in it. Same sums as RetailerRepository.GetBalanceAsync, for many retailers.
        var rows = await _dbContext.Retailers
            .Select(r => new
            {
                r.Id,
                r.Code,
                r.Name,
                r.CreditLimit,
                Unbilled = _dbContext.Orders
                    .Where(o => o.RetailerId == r.Id && (o.Status == OrderStatus.Placed || o.Status == OrderStatus.Approved))
                    .Sum(o => o.Total),
                Invoiced = _dbContext.Invoices.Where(i => i.RetailerId == r.Id).Sum(i => i.Amount),
                PastDue = _dbContext.Invoices.Where(i => i.RetailerId == r.Id && i.DueAtUtc < utcNow).Sum(i => i.Amount),
                Paid = _dbContext.Payments.Where(p => p.RetailerId == r.Id).Sum(p => p.Amount)
            })
            .OrderByDescending(x => x.Unbilled + x.Invoiced - x.Paid)
            .ThenBy(x => x.Name)
            .ToPagedResultAsync(page, pageSize, cancellationToken);

        // Outstanding and overdue come from the domain rules, not from SQL.
        return rows.Map(x => new RetailerBalanceRow(
            x.Id, x.Code, x.Name, x.CreditLimit, new RetailerBalance(x.Unbilled, x.Invoiced, x.Paid, x.PastDue)));
    }

    public async Task<IReadOnlyList<ProductSalesRow>> ListSalesByProductAsync(
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default)
    {
        // Sales count when the goods are invoiced (dispatched), not when ordered.
        // Name and SKU come from the line snapshots; MAX picks one if a product was renamed in the period.
        var rows = await _dbContext.Invoices
            .Where(i => i.IssuedAtUtc >= fromUtc && i.IssuedAtUtc < toUtc)
            .Join(_dbContext.OrderLines, i => i.OrderId, l => l.OrderId, (i, l) => l)
            .GroupBy(l => l.ProductId)
            .OrderByDescending(g => g.Sum(l => l.LineTotal))
            .Select(g => new
            {
                ProductId = g.Key,
                Sku = g.Max(l => l.Sku)!,
                ProductName = g.Max(l => l.ProductName)!,
                Quantity = g.Sum(l => l.Quantity),
                FreeQuantity = g.Sum(l => l.FreeQuantity),
                Revenue = g.Sum(l => l.LineTotal)
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(r => new ProductSalesRow(r.ProductId, r.Sku, r.ProductName, r.Quantity, r.FreeQuantity, r.Revenue))
            .ToList();
    }
}
