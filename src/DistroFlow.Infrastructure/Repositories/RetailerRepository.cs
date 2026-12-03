using DistroFlow.Application.Common;
using DistroFlow.Application.Interfaces.Repositories;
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
        int page,
        int pageSize,
        CancellationToken cancellationToken = default) =>
        _dbContext.Retailers
            .AsNoTracking()
            .OrderBy(r => r.Name)
            .ThenBy(r => r.Id)
            .ToPagedResultAsync(page, pageSize, cancellationToken);

    public Task<Retailer?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _dbContext.Retailers.SingleOrDefaultAsync(r => r.Id == id, cancellationToken);

    public Task<Retailer?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default) =>
        _dbContext.Retailers.AsNoTracking().SingleOrDefaultAsync(r => r.Id == id, cancellationToken);
}
