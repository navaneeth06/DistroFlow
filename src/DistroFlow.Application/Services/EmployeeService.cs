using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Common;
using DistroFlow.Application.DTOs.Employees;
using DistroFlow.Application.Emails;
using DistroFlow.Application.Errors;
using DistroFlow.Application.Interfaces.Email;
using DistroFlow.Application.Interfaces.Identity;
using DistroFlow.Application.Interfaces.Persistence;
using DistroFlow.Application.Interfaces.Repositories;
using DistroFlow.Application.Interfaces.Services;
using DistroFlow.Domain.Constants;
using DistroFlow.Domain.Entities;
using Microsoft.Extensions.Options;

namespace DistroFlow.Application.Services;

// Employees are loaded through the tenant query filter, so another distributor's employee
// is simply "not found" (404, never 403).
public class EmployeeService : IEmployeeService
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly ITenantRepository _tenantRepository;
    private readonly IIdentityService _identityService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentTenant _currentTenant;
    private readonly IEmailQueue _emailQueue;
    private readonly FrontendOptions _frontend;
    private readonly INotificationService _notificationService;

    public EmployeeService(
        IEmployeeRepository employeeRepository,
        ITenantRepository tenantRepository,
        IIdentityService identityService,
        IUnitOfWork unitOfWork,
        ICurrentTenant currentTenant,
        IEmailQueue emailQueue,
        IOptions<FrontendOptions> frontendOptions,
        INotificationService notificationService)
    {
        _employeeRepository = employeeRepository;
        _tenantRepository = tenantRepository;
        _identityService = identityService;
        _unitOfWork = unitOfWork;
        _currentTenant = currentTenant;
        _emailQueue = emailQueue;
        _frontend = frontendOptions.Value;
        _notificationService = notificationService;
    }

    public async Task<PagedResult<EmployeeResponse>> ListAsync(
        PageRequest request,
        CancellationToken cancellationToken = default)
    {
        var employees = await _employeeRepository.ListAsync(request.Page, request.PageSize, cancellationToken);

        var userIds = employees.Items.Where(e => e.UserId is not null).Select(e => e.UserId!.Value).ToList();
        var logins = await _identityService.GetLoginInfoAsync(userIds, cancellationToken);

        return employees.Map(e => MapToResponse(e, e.UserId is { } id ? logins.GetValueOrDefault(id) : null));
    }

    public async Task<Result<EmployeeResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var employee = await _employeeRepository.GetByIdReadOnlyAsync(id, cancellationToken);
        if (employee is null)
            return EmployeeErrors.NotFound;

        return MapToResponse(employee, await LoadLoginAsync(employee.UserId, cancellationToken));
    }

    public async Task<Result<EmployeeResponse>> InviteAsync(
        InviteEmployeeRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = _currentTenant.RequireTenantId();

        var tenant = await _tenantRepository.GetByIdReadOnlyAsync(tenantId, cancellationToken)
            ?? throw new InvalidOperationException($"Current tenant {tenantId} not found.");

        Employee employee;
        Guid userId;
        await using (var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken))
        {
            var created = await _identityService.CreateInvitedUserAsync(
                tenantId, request.Email, request.Roles, cancellationToken);

            if (created.Error?.Type == ErrorType.Conflict)
                return EmployeeErrors.EmailInUse;

            if (!created.IsSuccess)
                throw new InvalidOperationException($"Unexpected login creation error: {created.Error!.Message}");

            userId = created.Value;
            employee = new Employee
            {
                TenantId = tenantId,
                UserId = userId,
                FullName = request.FullName.Trim(),
                Phone = request.Phone.NullIfBlank(),
                EmployeeCode = request.EmployeeCode.NullIfBlank(),
                CreatedAtUtc = DateTime.UtcNow
            };
            _employeeRepository.Add(employee);

            try
            {
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (UniqueConstraintViolationException ex)
                when (ex.ConstraintName == ConstraintNames.EmployeeCodePerTenant)
            {
                return EmployeeErrors.EmployeeCodeInUse; // no commit, so the login is rolled back
            }

            await transaction.CommitAsync(cancellationToken);
        }

        // Queued after commit, so the email never points at an employee that was rolled back.
        await QueueInvitationAsync(employee, userId, request.Email, tenant.Name, cancellationToken);

        return MapToResponse(employee, await LoadLoginAsync(userId, cancellationToken));
    }

    public async Task<Result<EmployeeResponse>> UpdateAsync(
        Guid employeeId,
        UpdateEmployeeRequest request,
        CancellationToken cancellationToken = default)
    {
        var employee = await _employeeRepository.GetByIdAsync(employeeId, cancellationToken);
        if (employee is null)
            return EmployeeErrors.NotFound;

        if (employee.Status == EmployeeStatus.Anonymised)
            return EmployeeErrors.Anonymised;

        employee.UpdateProfile(
            request.FullName.Trim(),
            request.Phone.NullIfBlank(),
            request.EmployeeCode.NullIfBlank(),
            DateTime.UtcNow);

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException ex)
            when (ex.ConstraintName == ConstraintNames.EmployeeCodePerTenant)
        {
            return EmployeeErrors.EmployeeCodeInUse;
        }

        return MapToResponse(employee, await LoadLoginAsync(employee.UserId, cancellationToken));
    }

    public async Task<Result<EmployeeResponse>> ChangeRolesAsync(
        Guid employeeId,
        ChangeEmployeeRolesRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = _currentTenant.RequireTenantId();

        await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);

        // Serialises admin-affecting changes per distributor, so the admin count below can't be stale.
        await _tenantRepository.LockForUpdateAsync(tenantId, cancellationToken);

        var employee = await _employeeRepository.GetByIdReadOnlyAsync(employeeId, cancellationToken);
        if (employee is null)
            return EmployeeErrors.NotFound;

        if (employee.UserId is not { } userId)
            return EmployeeErrors.Anonymised;

        var login = await LoadLoginAsync(userId, cancellationToken);
        var removesAdministrator =
            login?.Roles.Contains(EmployeeRoles.Administrator) == true &&
            !request.Roles.Contains(EmployeeRoles.Administrator);

        if (removesAdministrator && employee.IsActive &&
            await _identityService.CountActiveAdministratorsAsync(tenantId, cancellationToken) <= 1)
        {
            return EmployeeErrors.LastAdministrator;
        }

        await _identityService.ReplaceRolesAsync(userId, request.Roles, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return MapToResponse(employee, await LoadLoginAsync(userId, cancellationToken));
    }

    public async Task<Result<EmployeeResponse>> DeactivateAsync(
        Guid employeeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = _currentTenant.RequireTenantId();

        await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);
        await _tenantRepository.LockForUpdateAsync(tenantId, cancellationToken);

        var employee = await _employeeRepository.GetByIdAsync(employeeId, cancellationToken);
        if (employee is null)
            return EmployeeErrors.NotFound;

        if (employee.Status == EmployeeStatus.Anonymised || employee.UserId is not { } userId)
            return EmployeeErrors.Anonymised;

        var login = await LoadLoginAsync(userId, cancellationToken);

        if (employee.Status == EmployeeStatus.Deactivated)
            return MapToResponse(employee, login);

        if (login?.Roles.Contains(EmployeeRoles.Administrator) == true &&
            await _identityService.CountActiveAdministratorsAsync(tenantId, cancellationToken) <= 1)
        {
            return EmployeeErrors.LastAdministrator;
        }

        employee.Deactivate(DateTime.UtcNow);
        await _identityService.SetLoginActiveAsync(userId, isActive: false, cancellationToken);
        var roles = string.Join(", ", login?.Roles ?? []);
        var by = await _notificationService.CurrentEmployeeNameAsync(cancellationToken) is { } name ? $" by {name}" : "";
        await _notificationService.AddForRolesAsync(
            tenantId,
            [EmployeeRoles.Administrator],
            $"{employee.FullName} ({roles}) was deactivated{by}",
            $"/employees/{employee.Id}",
            cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        // They can't sign in to see a bell, so tell them by email.
        if (login?.Email is { } email)
        {
            var tenant = await _tenantRepository.GetByIdReadOnlyAsync(tenantId, cancellationToken)
                ?? throw new InvalidOperationException($"Tenant {tenantId} not found.");
            await _emailQueue.QueueAsync(AccessRemovedEmail.Create(email, employee.FullName, tenant.Name), cancellationToken);
        }

        return MapToResponse(employee, login);
    }

    public async Task<Result<EmployeeResponse>> ReactivateAsync(
        Guid employeeId,
        CancellationToken cancellationToken = default)
    {
        // No tenant lock: reactivating can't remove an administrator. If the email was taken
        // in the meantime, the unique index on active emails rejects it.
        await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);

        var employee = await _employeeRepository.GetByIdAsync(employeeId, cancellationToken);
        if (employee is null)
            return EmployeeErrors.NotFound;

        if (employee.Status == EmployeeStatus.Anonymised || employee.UserId is not { } userId)
            return EmployeeErrors.Anonymised;

        if (employee.Status == EmployeeStatus.Active)
            return MapToResponse(employee, await LoadLoginAsync(userId, cancellationToken));

        employee.Reactivate(DateTime.UtcNow);

        var activated = await _identityService.SetLoginActiveAsync(userId, isActive: true, cancellationToken);
        if (!activated.IsSuccess)
            return EmployeeErrors.EmailTakenOnReactivate; // no commit, so the employee change is rolled back

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return MapToResponse(employee, await LoadLoginAsync(userId, cancellationToken));
    }

    public async Task<Result<EmployeeResponse>> AnonymiseAsync(
        Guid employeeId,
        CancellationToken cancellationToken = default)
    {
        // No tenant lock: only deactivated employees, so it can't remove an active administrator.
        await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);

        var employee = await _employeeRepository.GetByIdAsync(employeeId, cancellationToken);
        if (employee is null)
            return EmployeeErrors.NotFound;

        if (employee.Status == EmployeeStatus.Anonymised || employee.UserId is not { } userId)
            return EmployeeErrors.Anonymised;

        if (employee.Status == EmployeeStatus.Active)
            return EmployeeErrors.DeactivateFirst;

        employee.Anonymise(DateTime.UtcNow);
        await _identityService.DeleteUserAsync(userId, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return MapToResponse(employee, login: null);
    }

    public async Task<Result> ResendInviteAsync(
        Guid employeeId,
        CancellationToken cancellationToken = default)
    {
        var employee = await _employeeRepository.GetByIdReadOnlyAsync(employeeId, cancellationToken);
        if (employee is null)
            return EmployeeErrors.NotFound;

        if (!employee.IsActive || employee.UserId is not { } userId)
            return EmployeeErrors.NotActive;

        if (await _identityService.HasPasswordAsync(userId, cancellationToken))
            return EmployeeErrors.InviteAlreadyAccepted;

        var tenant = await _tenantRepository.GetByIdReadOnlyAsync(employee.TenantId, cancellationToken)
            ?? throw new InvalidOperationException($"Tenant {employee.TenantId} not found.");

        var email = (await LoadLoginAsync(userId, cancellationToken))?.Email
            ?? throw new InvalidOperationException($"Login {userId} has no email.");

        await QueueInvitationAsync(employee, userId, email, tenant.Name, cancellationToken);
        return Result.Success();
    }

    private async Task QueueInvitationAsync(
        Employee employee,
        Guid userId,
        string email,
        string distributorName,
        CancellationToken cancellationToken)
    {
        var token = await _identityService.GeneratePasswordSetupTokenAsync(userId, cancellationToken);
        var link = $"{_frontend.BaseUrl.TrimEnd('/')}/set-password" +
                   $"?userId={userId}&token={Uri.EscapeDataString(token)}";

        await _emailQueue.QueueAsync(
            InvitationEmail.Create(email, employee.FullName, distributorName, link),
            cancellationToken);
    }

    private async Task<LoginInfo?> LoadLoginAsync(Guid? userId, CancellationToken cancellationToken)
    {
        if (userId is not { } id)
            return null;

        var logins = await _identityService.GetLoginInfoAsync([id], cancellationToken);
        return logins.GetValueOrDefault(id);
    }

    // Anonymised employees have no login, so no email or roles.
    private static EmployeeResponse MapToResponse(Employee employee, LoginInfo? login) => new()
    {
        Id = employee.Id,
        FullName = employee.FullName,
        Email = login?.Email,
        Phone = employee.Phone,
        EmployeeCode = employee.EmployeeCode,
        Status = employee.Status.ToString(),
        Roles = login?.Roles ?? [],
        CreatedAtUtc = employee.CreatedAtUtc,
        UpdatedAtUtc = employee.UpdatedAtUtc
    };
}
