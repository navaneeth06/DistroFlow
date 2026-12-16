using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Common;
using DistroFlow.Application.DTOs.Notifications;
using DistroFlow.Application.Emails;
using DistroFlow.Application.Errors;
using DistroFlow.Application.Interfaces.Email;
using DistroFlow.Application.Interfaces.Identity;
using DistroFlow.Application.Interfaces.Persistence;
using DistroFlow.Application.Interfaces.Repositories;
using DistroFlow.Application.Interfaces.Services;
using DistroFlow.Domain.Entities;
using Microsoft.Extensions.Options;

namespace DistroFlow.Application.Services;

public class NotificationService : INotificationService
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IIdentityService _identityService;
    private readonly IEmailQueue _emailQueue;
    private readonly FrontendOptions _frontend;
    private readonly ICurrentEmployee _currentEmployee;
    private readonly IEmployeeRepository _employeeRepository;

    public NotificationService(
        INotificationRepository notificationRepository,
        IUnitOfWork unitOfWork,
        IIdentityService identityService,
        IEmailQueue emailQueue,
        IOptions<FrontendOptions> frontendOptions,
        ICurrentEmployee currentEmployee,
        IEmployeeRepository employeeRepository)
    {
        _notificationRepository = notificationRepository;
        _unitOfWork = unitOfWork;
        _identityService = identityService;
        _emailQueue = emailQueue;
        _frontend = frontendOptions.Value;
        _currentEmployee = currentEmployee;
        _employeeRepository = employeeRepository;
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

    public async Task<string?> CurrentEmployeeNameAsync(CancellationToken cancellationToken = default)
    {
        if (_currentEmployee.EmployeeId is not { } employeeId)
            return null;

        var employee = await _employeeRepository.GetByIdReadOnlyAsync(employeeId, cancellationToken);
        return employee?.FullName;
    }

    public async Task<IReadOnlyList<StaffContact>> AddForRolesAsync(
        Guid tenantId,
        IReadOnlyCollection<string> roles,
        string message,
        string link,
        CancellationToken cancellationToken = default)
    {
        var recipients = await _identityService.ListActiveStaffInRolesAsync(tenantId, roles, cancellationToken);
        var now = DateTime.UtcNow;

        _notificationRepository.AddRange(
            recipients.Select(r => Notification.Create(tenantId, r.EmployeeId, message, link, now)));

        return recipients;
    }

    public async Task EmailAsync(
        IReadOnlyList<StaffContact> recipients,
        string message,
        string link,
        CancellationToken cancellationToken = default)
    {
        var pageUrl = _frontend.BaseUrl.TrimEnd('/') + link;

        foreach (var recipient in recipients)
            await _emailQueue.QueueAsync(NotificationEmail.Create(recipient.Email, message, pageUrl), cancellationToken);
    }

    private static NotificationResponse MapToResponse(Notification notification) => new()
    {
        Id = notification.Id,
        Message = notification.Message,
        Link = notification.Link,
        CreatedAtUtc = notification.CreatedAtUtc,
        IsRead = notification.IsRead
    };
}
