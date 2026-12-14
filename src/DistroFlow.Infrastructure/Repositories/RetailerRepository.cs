using DistroFlow.Application.Common;
using DistroFlow.Application.Interfaces.Repositories;
using DistroFlow.Domain.Billing;
using DistroFlow.Domain.Entities;
using DistroFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DistroFlow.Infrastructure.Repositories;

public class RetailerRepository : IRetailerRepository
{
    private readonly AppDbContext _dbContext;

    public RetailerRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public void Add(Retailer retailer) => _dbContext.Retailers.Add(retailer);

    public Task<PagedResult<Retailer>> ListAsync(
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Retailers.AsNoTracking();

        if (search is not null)
        {
            var pattern = SearchPattern.Contains(search);
            query = query.Where(r =>
                EF.Functions.ILike(r.Name, pattern, SearchPattern.EscapeCharacter) ||
                EF.Functions.ILike(r.Code, pattern, SearchPattern.EscapeCharacter) ||
                EF.Functions.ILike(r.Phone, pattern, SearchPattern.EscapeCharacter));
        }

        return query
            .OrderBy(r => r.Name)
            .ThenBy(r => r.Id)
            .ToPagedResultAsync(page, pageSize, cancellationToken);
    }

    public Task<Retailer?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _dbContext.Retailers.SingleOrDefaultAsync(r => r.Id == id, cancellationToken);

    public Task<Retailer?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default) =>
        _dbContext.Retailers.AsNoTracking().SingleOrDefaultAsync(r => r.Id == id, cancellationToken);

    public Task<Retailer?> FindByOrderLinkHashAsync(string tokenHash, CancellationToken cancellationToken = default) =>
        // Cross-tenant by design, like login: opening a link is how the tenant becomes known.
        _dbContext.Retailers
            .IgnoreQueryFilters()
            .AsNoTracking()
            .SingleOrDefaultAsync(r => r.OrderLinkTokenHash == tokenHash, cancellationToken);

    public async Task<RetailerBalance> GetBalanceAsync(
        Guid retailerId,
        DateTime utcNow,
        CancellationToken cancellationToken = default)
    {
        // Dispatched and delivered orders are counted through their invoices, so only these two here.
        var unbilled = await _dbContext.Orders
            .Where(o => o.RetailerId == retailerId && (o.Status == OrderStatus.Placed || o.Status == OrderStatus.Approved))
            .SumAsync(o => o.Total, cancellationToken);

        var invoices = _dbContext.Invoices.Where(i => i.RetailerId == retailerId);
        var invoiced = await invoices.SumAsync(i => i.Amount, cancellationToken);
        var pastDue = await invoices.Where(i => i.DueAtUtc < utcNow).SumAsync(i => i.Amount, cancellationToken);

        var paid = await _dbContext.Payments
            .Where(p => p.RetailerId == retailerId)
            .SumAsync(p => p.Amount, cancellationToken);

        return new RetailerBalance(unbilled, invoiced, paid, pastDue);
    }

    public async Task LockForUpdateAsync(
        Guid tenantId,
        Guid retailerId,
        CancellationToken cancellationToken = default)
    {
        // Without a transaction the lock would be released as soon as the statement ends.
        if (_dbContext.Database.CurrentTransaction is null)
            throw new InvalidOperationException("LockForUpdateAsync must be called inside a transaction.");

        // Raw SQL skips the query filter, so the tenant check is written out here.
        await _dbContext.Database.ExecuteSqlAsync(
            $"""SELECT 1 FROM "Retailers" WHERE "Id" = {retailerId} AND "TenantId" = {tenantId} FOR UPDATE""",
            cancellationToken);
    }
}
