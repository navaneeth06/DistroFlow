using DistroFlow.Application.Common;
using DistroFlow.Application.Interfaces.Repositories;
using DistroFlow.Domain.Entities;
using DistroFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DistroFlow.Infrastructure.Repositories;

public class NotificationRepository : INotificationRepository
{
    private readonly AppDbContext _dbContext;

    public NotificationRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public void AddRange(IEnumerable<Notification> notifications) =>
        _dbContext.Notifications.AddRange(notifications);

    public Task<PagedResult<Notification>> ListAsync(
        Guid employeeId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default) =>
        _dbContext.Notifications
            .AsNoTracking()
            .Where(n => n.EmployeeId == employeeId)
            .OrderByDescending(n => n.CreatedAtUtc)
            .ThenByDescending(n => n.Id)
            .ToPagedResultAsync(page, pageSize, cancellationToken);

    public Task<int> CountUnreadAsync(Guid employeeId, CancellationToken cancellationToken = default) =>
        _dbContext.Notifications
            .CountAsync(n => n.EmployeeId == employeeId && n.ReadAtUtc == null, cancellationToken);

    public Task<Notification?> GetAsync(Guid employeeId, Guid id, CancellationToken cancellationToken = default) =>
        _dbContext.Notifications
            .FirstOrDefaultAsync(n => n.Id == id && n.EmployeeId == employeeId, cancellationToken);

    public Task MarkAllReadAsync(Guid employeeId, DateTime utcNow, CancellationToken cancellationToken = default) =>
        _dbContext.Notifications
            .Where(n => n.EmployeeId == employeeId && n.ReadAtUtc == null)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.ReadAtUtc, utcNow), cancellationToken);
}
