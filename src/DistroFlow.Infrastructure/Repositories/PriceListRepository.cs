using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Products;
using DistroFlow.Application.Interfaces.Repositories;
using DistroFlow.Domain.Entities;
using DistroFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DistroFlow.Infrastructure.Repositories;

public class PriceListRepository : IPriceListRepository
{
    private readonly AppDbContext _dbContext;

    public PriceListRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public void Add(PriceList priceList) => _dbContext.PriceLists.Add(priceList);

    public Task<PagedResult<PriceList>> ListAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default) =>
        _dbContext.PriceLists
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .ThenBy(p => p.Id)
            .ToPagedResultAsync(page, pageSize, cancellationToken);

    public Task<PriceList?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _dbContext.PriceLists
            .Include(p => p.Items)
            .SingleOrDefaultAsync(p => p.Id == id, cancellationToken);

    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) =>
        _dbContext.PriceLists.AnyAsync(p => p.Id == id, cancellationToken);

    public Task<Dictionary<Guid, decimal>> GetPricesAsync(
        Guid priceListId,
        IReadOnlyCollection<Guid> productIds,
        CancellationToken cancellationToken = default) =>
        _dbContext.PriceListItems
            .Where(i => i.PriceListId == priceListId && productIds.Contains(i.ProductId))
            .ToDictionaryAsync(i => i.ProductId, i => i.Price, cancellationToken);

    public Task<PriceList?> GetDetailsAsync(Guid id, CancellationToken cancellationToken = default) =>
        _dbContext.PriceLists
            .AsNoTracking()
            .Include(p => p.Items)
            .ThenInclude(i => i.Product)
            .SingleOrDefaultAsync(p => p.Id == id, cancellationToken);

    public Task<PagedResult<PriceListItem>> ListActiveItemsAsync(
        Guid priceListId,
        ProductFilter filter,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var matching = _dbContext.Products.Matching(filter);

        return _dbContext.PriceListItems
            .AsNoTracking()
            .Include(i => i.Product)
            .Where(i => i.PriceListId == priceListId && i.Product.IsActive)
            .Where(i => matching.Any(p => p.Id == i.ProductId))
            .OrderBy(i => i.Product.Name)
            .ThenBy(i => i.ProductId)
            .ToPagedResultAsync(page, pageSize, cancellationToken);
    }

    public Task<CatalogueFacetsResponse> GetActiveFacetsAsync(
        Guid priceListId,
        ProductFilter filter,
        CancellationToken cancellationToken = default) =>
        _dbContext.Products
            .AsNoTracking()
            .Where(p => p.IsActive && _dbContext.PriceListItems.Any(i => i.PriceListId == priceListId && i.ProductId == p.Id))
            .ToFacetsAsync(filter, cancellationToken);
}
