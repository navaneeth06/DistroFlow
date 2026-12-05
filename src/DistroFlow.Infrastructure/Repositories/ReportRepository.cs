using DistroFlow.Application.Common;
using DistroFlow.Application.Interfaces.Repositories;
using DistroFlow.Domain.Billing;
using DistroFlow.Domain.Entities;
using DistroFlow.Infrastructure.Persistence;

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
}
