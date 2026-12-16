using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Common;
using DistroFlow.Application.DTOs.Notifications;
using DistroFlow.Application.Errors;
using DistroFlow.Application.Interfaces.Persistence;
using DistroFlow.Application.Interfaces.Repositories;
using DistroFlow.Application.Interfaces.Services;
using DistroFlow.Domain.Entities;

namespace DistroFlow.Application.Services;

public class NotificationService : INotificationService
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IUnitOfWork _unitOfWork;

    public NotificationService(INotificationRepository notificationRepository, IUnitOfWork unitOfWork)
    {
        _notificationRepository = notificationRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<NotificationResponse>> ListAsync(
        Guid employeeId,
        PageRequest request,
        CancellationToken cancellationToken = default)
    {
        var notifications = await _notificationRepository.ListAsync(employeeId, request.Page, request.PageSize, cancellationToken);
        return notifications.Map(MapToResponse);
    }

    public Task<int> CountUnreadAsync(Guid employeeId, CancellationToken cancellationToken = default) =>
        _notificationRepository.CountUnreadAsync(employeeId, cancellationToken);

    public async Task<Result> MarkReadAsync(Guid employeeId, Guid id, CancellationToken cancellationToken = default)
    {
        var notification = await _notificationRepository.GetAsync(employeeId, id, cancellationToken);
        if (notification is null)
            return NotificationErrors.NotFound;

        notification.MarkRead(DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    public Task MarkAllReadAsync(Guid employeeId, CancellationToken cancellationToken = default) =>
        _notificationRepository.MarkAllReadAsync(employeeId, DateTime.UtcNow, cancellationToken);

    private static NotificationResponse MapToResponse(Notification notification) => new()
    {
        Id = notification.Id,
        Message = notification.Message,
        Link = notification.Link,
        CreatedAtUtc = notification.CreatedAtUtc,
        IsRead = notification.IsRead
    };
}
