using DistroFlow.Application.Common;
using DistroFlow.Application.Interfaces.Repositories;
using DistroFlow.Domain.Entities;
using DistroFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DistroFlow.Infrastructure.Repositories;

public class SchemeRepository : ISchemeRepository
{
    private readonly AppDbContext _dbContext;

    public SchemeRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public void Add(Scheme scheme) => _dbContext.Schemes.Add(scheme);

    public Task<PagedResult<Scheme>> ListAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default) =>
        _dbContext.Schemes
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .ThenBy(s => s.Id)
            .ToPagedResultAsync(page, pageSize, cancellationToken);

    public Task<Scheme?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _dbContext.Schemes.SingleOrDefaultAsync(s => s.Id == id, cancellationToken);

    public Task<Scheme?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default) =>
        _dbContext.Schemes.AsNoTracking().SingleOrDefaultAsync(s => s.Id == id, cancellationToken);

    public Task<List<Scheme>> ListValidForProductsAsync(
        IReadOnlyCollection<Guid> productIds,
        DateTime utcNow,
        CancellationToken cancellationToken = default) =>
        _dbContext.Schemes
            .AsNoTracking()
            .Where(s => productIds.Contains(s.ProductId) && s.ValidFromUtc <= utcNow && s.ValidToUtc > utcNow)
            .ToListAsync(cancellationToken);
}
