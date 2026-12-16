using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Common;
using DistroFlow.Application.DTOs.Notifications;

namespace DistroFlow.Application.Interfaces.Services;

public interface INotificationService
{
    Task<PagedResult<NotificationResponse>> ListAsync(Guid employeeId, PageRequest request, CancellationToken cancellationToken = default);

    Task<int> CountUnreadAsync(Guid employeeId, CancellationToken cancellationToken = default);

    Task<Result> MarkReadAsync(Guid employeeId, Guid id, CancellationToken cancellationToken = default);

    Task MarkAllReadAsync(Guid employeeId, CancellationToken cancellationToken = default);
}
