using DistroFlow.Application.Common;
using DistroFlow.Application.Interfaces.Repositories;
using DistroFlow.Domain.Entities;
using DistroFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DistroFlow.Infrastructure.Repositories;

public class PaymentRepository : IPaymentRepository
{
    private readonly AppDbContext _dbContext;

    public PaymentRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public void Add(Payment payment) => _dbContext.Payments.Add(payment);

    public Task<PagedResult<Payment>> ListAsync(
        Guid? retailerId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default) =>
        _dbContext.Payments
            .AsNoTracking()
            .Where(p => retailerId == null || p.RetailerId == retailerId)
            .OrderByDescending(p => p.ReceivedOn)
            .ThenByDescending(p => p.RecordedAtUtc)
            .ToPagedResultAsync(page, pageSize, cancellationToken);
}
