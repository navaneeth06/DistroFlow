using DistroFlow.Application.Common;
using DistroFlow.Application.Interfaces.Repositories;
using DistroFlow.Domain.Entities;
using DistroFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DistroFlow.Infrastructure.Repositories;

public class InvoiceRepository : IInvoiceRepository
{
    private readonly AppDbContext _dbContext;

    public InvoiceRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public void Add(Invoice invoice) => _dbContext.Invoices.Add(invoice);

    public Task<PagedResult<Invoice>> ListAsync(
        Guid? retailerId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default) =>
        _dbContext.Invoices
            .AsNoTracking()
            .Where(i => retailerId == null || i.RetailerId == retailerId)
            .OrderByDescending(i => i.Number)
            .ToPagedResultAsync(page, pageSize, cancellationToken);

    public Task<Invoice?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default) =>
        _dbContext.Invoices
            .AsNoTracking()
            .SingleOrDefaultAsync(i => i.Id == id, cancellationToken);
}
