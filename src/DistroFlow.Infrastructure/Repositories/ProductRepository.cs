using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Products;
using DistroFlow.Application.Interfaces.Repositories;
using DistroFlow.Domain.Entities;
using DistroFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DistroFlow.Infrastructure.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly AppDbContext _dbContext;

    public ProductRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public void Add(Product product) => _dbContext.Products.Add(product);

    public Task<PagedResult<Product>> ListAsync(
        ProductFilter filter,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default) =>
        _dbContext.Products
            .AsNoTracking()
            .Matching(filter)
            .OrderBy(p => p.Name)
            .ThenBy(p => p.Id)
            .ToPagedResultAsync(page, pageSize, cancellationToken);

    public Task<CatalogueFacetsResponse> GetFacetsAsync(
        ProductFilter filter,
        CancellationToken cancellationToken = default) =>
        _dbContext.Products.AsNoTracking().ToFacetsAsync(filter, cancellationToken);

    public Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _dbContext.Products.SingleOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<bool> TryReserveStockAsync(
        Guid productId,
        int quantity,
        CancellationToken cancellationToken = default)
    {
        // UPDATE ... SET "StockReserved" = "StockReserved" + @quantity
        // WHERE "Id" = @id AND "StockOnHand" - "StockReserved" >= @quantity (plus the tenant filter).
        // The check and the change are one statement, so no other order can slip in between.
        var updated = await _dbContext.Products
            .Where(p => p.Id == productId && p.StockOnHand - p.StockReserved >= quantity)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.StockReserved, p => p.StockReserved + quantity), cancellationToken);

        return updated == 1;
    }

    public Task ReleaseStockAsync(Guid productId, int quantity, CancellationToken cancellationToken = default) =>
        _dbContext.Products
            .Where(p => p.Id == productId)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.StockReserved, p => p.StockReserved - quantity), cancellationToken);

    public Task DeductStockAsync(Guid productId, int quantity, CancellationToken cancellationToken = default) =>
        _dbContext.Products
            .Where(p => p.Id == productId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(p => p.StockOnHand, p => p.StockOnHand - quantity)
                .SetProperty(p => p.StockReserved, p => p.StockReserved - quantity), cancellationToken);

    public async Task LockForUpdateAsync(
        Guid tenantId,
        Guid productId,
        CancellationToken cancellationToken = default)
    {
        // Without a transaction the lock would be released as soon as the statement ends.
        if (_dbContext.Database.CurrentTransaction is null)
            throw new InvalidOperationException("LockForUpdateAsync must be called inside a transaction.");

        // Raw SQL skips the query filter, so the tenant check is written out here.
        await _dbContext.Database.ExecuteSqlAsync(
            $"""SELECT 1 FROM "Products" WHERE "Id" = {productId} AND "TenantId" = {tenantId} FOR UPDATE""",
            cancellationToken);
    }

    public Task<Product?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default) =>
        _dbContext.Products.AsNoTracking().SingleOrDefaultAsync(p => p.Id == id, cancellationToken);

    public Task<List<Product>> GetByIdsReadOnlyAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default) =>
        _dbContext.Products.AsNoTracking().Where(p => ids.Contains(p.Id)).ToListAsync(cancellationToken);
}
