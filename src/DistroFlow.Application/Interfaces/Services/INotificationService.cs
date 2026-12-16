using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Common;
using DistroFlow.Application.DTOs.Notifications;
using DistroFlow.Application.Interfaces.Identity;

namespace DistroFlow.Application.Interfaces.Services;

public interface INotificationService
{
    Task<PagedResult<NotificationResponse>> ListAsync(Guid employeeId, PageRequest request, CancellationToken cancellationToken = default);

    Task<int> CountUnreadAsync(Guid employeeId, CancellationToken cancellationToken = default);

    Task<Result> MarkReadAsync(Guid employeeId, Guid id, CancellationToken cancellationToken = default);

    Task MarkAllReadAsync(Guid employeeId, CancellationToken cancellationToken = default);

    // Null when no employee is signed in, e.g. a retailer ordering through their link.
    Task<string?> CurrentEmployeeNameAsync(CancellationToken cancellationToken = default);

    // Saved by the caller's SaveChanges, so the notifications commit or roll back with the event.
    Task<IReadOnlyList<StaffContact>> AddForRolesAsync(
        Guid tenantId,
        IReadOnlyCollection<string> roles,
        string message,
        string link,
        CancellationToken cancellationToken = default);

    // Call after the commit, so a rolled-back event never sends an email.
    Task EmailAsync(
        IReadOnlyList<StaffContact> recipients,
        string message,
        string link,
        CancellationToken cancellationToken = default);
}
