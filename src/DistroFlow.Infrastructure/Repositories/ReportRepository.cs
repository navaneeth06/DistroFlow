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
        var rows = await BalanceSums(utcNow)
            .OrderByDescending(x => x.Unbilled + x.Invoiced - x.Paid)
            .ThenBy(x => x.Name)
            .ToPagedResultAsync(page, pageSize, cancellationToken);

        // Outstanding and overdue come from the domain rules, not from SQL.
        return rows.Map(x => new RetailerBalanceRow(
            x.Id, x.Code, x.Name, x.CreditLimit, new RetailerBalance(x.Unbilled, x.Invoiced, x.Paid, x.PastDue)));
    }

    public async Task<IReadOnlyList<RetailerBalance>> ListAllBalancesAsync(DateTime utcNow, CancellationToken cancellationToken = default)
    {
        // Overdue is worked out per retailer, so the rows are summed here, not in SQL.
        // Fine for a distributor's few hundred retailers.
        var rows = await BalanceSums(utcNow).ToListAsync(cancellationToken);

        return rows.Select(x => new RetailerBalance(x.Unbilled, x.Invoiced, x.Paid, x.PastDue)).ToList();
    }

    public async Task<IReadOnlyList<InvoicedAmount>> ListInvoicedAsync(
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default) =>
        await _dbContext.Invoices
            .Where(i => i.IssuedAtUtc >= fromUtc && i.IssuedAtUtc < toUtc)
            .OrderBy(i => i.IssuedAtUtc)
            .Select(i => new InvoicedAmount(i.IssuedAtUtc, i.Amount))
            .ToListAsync(cancellationToken);

    public Task<decimal> SumInvoicedAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default) =>
        _dbContext.Invoices
            .Where(i => i.IssuedAtUtc >= fromUtc && i.IssuedAtUtc < toUtc)
            .SumAsync(i => i.Amount, cancellationToken);

    public async Task<WorkCounts> GetWorkCountsAsync(int lowStockAt, CancellationToken cancellationToken = default)
    {
        var awaitingApproval = await _dbContext.Orders.CountAsync(o => o.Status == OrderStatus.Placed, cancellationToken);
        var awaitingDispatch = await _dbContext.Orders.CountAsync(o => o.Status == OrderStatus.Approved, cancellationToken);
        var lowStock = await _dbContext.Products
            .CountAsync(p => p.IsActive && p.StockOnHand - p.StockReserved <= lowStockAt, cancellationToken);

        return new WorkCounts(awaitingApproval, awaitingDispatch, lowStock);
    }

    public async Task<IReadOnlyList<LowStockProduct>> ListLowStockAsync(
        int lowStockAt,
        int take,
        CancellationToken cancellationToken = default) =>
        await _dbContext.Products
            .Where(p => p.IsActive && p.StockOnHand - p.StockReserved <= lowStockAt)
            .OrderBy(p => p.StockOnHand - p.StockReserved)
            .ThenBy(p => p.Name)
            .Take(take)
            .Select(p => new LowStockProduct(p.Id, p.Sku, p.Name, p.StockOnHand - p.StockReserved))
            .ToListAsync(cancellationToken);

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

    // One SQL query: a SUM subquery per column for each retailer. The tenant filter applies
    // to every table in it. Same sums as RetailerRepository.GetBalanceAsync, for many retailers.
    private IQueryable<RetailerSums> BalanceSums(DateTime utcNow) =>
        _dbContext.Retailers.Select(r => new RetailerSums
        {
            Id = r.Id,
            Code = r.Code,
            Name = r.Name,
            CreditLimit = r.CreditLimit,
            Unbilled = _dbContext.Orders
                .Where(o => o.RetailerId == r.Id && (o.Status == OrderStatus.Placed || o.Status == OrderStatus.Approved))
                .Sum(o => o.Total),
            Invoiced = _dbContext.Invoices.Where(i => i.RetailerId == r.Id).Sum(i => i.Amount),
            PastDue = _dbContext.Invoices.Where(i => i.RetailerId == r.Id && i.DueAtUtc < utcNow).Sum(i => i.Amount),
            Paid = _dbContext.Payments.Where(p => p.RetailerId == r.Id).Sum(p => p.Amount)
        });

    private sealed class RetailerSums
    {
        public Guid Id { get; init; }
        public string Code { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public decimal CreditLimit { get; init; }
        public decimal Unbilled { get; init; }
        public decimal Invoiced { get; init; }
        public decimal PastDue { get; init; }
        public decimal Paid { get; init; }
    }
}
