using DistroFlow.Application.Common;
using DistroFlow.Domain.Entities;

namespace DistroFlow.Application.Interfaces.Repositories;

public interface INotificationRepository
{
    void AddRange(IEnumerable<Notification> notifications);

    // Newest first.
    Task<PagedResult<Notification>> ListAsync(Guid employeeId, int page, int pageSize, CancellationToken cancellationToken = default);

    Task<int> CountUnreadAsync(Guid employeeId, CancellationToken cancellationToken = default);

    // Tracked. Null when it doesn't exist or belongs to someone else.
    Task<Notification?> GetAsync(Guid employeeId, Guid id, CancellationToken cancellationToken = default);

    Task MarkAllReadAsync(Guid employeeId, DateTime utcNow, CancellationToken cancellationToken = default);
}
