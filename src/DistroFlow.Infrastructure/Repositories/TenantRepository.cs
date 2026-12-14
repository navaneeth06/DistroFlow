using DistroFlow.Application.Interfaces.Repositories;
using DistroFlow.Domain.Entities;
using DistroFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DistroFlow.Infrastructure.Repositories;

public class TenantRepository : ITenantRepository
{
    private readonly AppDbContext _dbContext;

    public TenantRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public void Add(Tenant tenant)
    {
        _dbContext.Tenants.Add(tenant);
    }

    public async Task<Tenant?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Tenants
            .FirstOrDefaultAsync(
                t => t.Id == id,
                cancellationToken);
    }

    public async Task<Tenant?> GetByIdReadOnlyAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Tenants
            .AsNoTracking()
            .FirstOrDefaultAsync(
                t => t.Id == id,
                cancellationToken);
    }

    public async Task LockForUpdateAsync(
        Guid tenantId,
        CancellationToken cancellationToken = default)
    {
        // Without a transaction the lock would be released as soon as the statement ends.
        if (_dbContext.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("LockForUpdateAsync must be called inside a transaction.");
        }

        await _dbContext.Database.ExecuteSqlAsync(
            $"""SELECT 1 FROM "Tenants" WHERE "Id" = {tenantId} FOR UPDATE""",
            cancellationToken);
    }

    public Task<int> NextOrderNumberAsync(Guid tenantId, CancellationToken cancellationToken = default) =>
        NextNumberAsync(
            $"""
            UPDATE "Tenants" SET "LastOrderNumber" = "LastOrderNumber" + 1
            WHERE "Id" = {tenantId}
            RETURNING "LastOrderNumber"
            """,
            cancellationToken);

    public Task<int> NextInvoiceNumberAsync(Guid tenantId, CancellationToken cancellationToken = default) =>
        NextNumberAsync(
            $"""
            UPDATE "Tenants" SET "LastInvoiceNumber" = "LastInvoiceNumber" + 1
            WHERE "Id" = {tenantId}
            RETURNING "LastInvoiceNumber"
            """,
            cancellationToken);

    // Outside a transaction the lock would be released at once and a failed save would leave a gap.
    private async Task<int> NextNumberAsync(FormattableString sql, CancellationToken cancellationToken)
    {
        if (_dbContext.Database.CurrentTransaction is null)
            throw new InvalidOperationException("Document numbers must be taken inside a transaction.");

        var numbers = await _dbContext.Database.SqlQuery<int>(sql).ToListAsync(cancellationToken);
        return numbers.Single();
    }
}
