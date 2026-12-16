using DistroFlow.Application.Common;
using DistroFlow.Application.DTOs.Auth;
using DistroFlow.Application.Errors;
using DistroFlow.Application.Interfaces.Identity;
using DistroFlow.Application.Interfaces.Persistence;
using DistroFlow.Application.Interfaces.Repositories;
using DistroFlow.Application.Interfaces.Services;
using DistroFlow.Domain.Constants;
using DistroFlow.Domain.Entities;

namespace DistroFlow.Application.Services;

public class AuthService : IAuthService
{
    private readonly ITenantRepository _tenantRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IIdentityService _identityService;
    private readonly ITokenService _tokenService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationService _notificationService;

    public AuthService(
        ITenantRepository tenantRepository,
        IEmployeeRepository employeeRepository,
        IIdentityService identityService,
        ITokenService tokenService,
        IUnitOfWork unitOfWork,
        INotificationService notificationService)
    {
        _tenantRepository = tenantRepository;
        _employeeRepository = employeeRepository;
        _identityService = identityService;
        _tokenService = tokenService;
        _unitOfWork = unitOfWork;
        _notificationService = notificationService;
    }

    public async Task<Result> SetPasswordAsync(
        SetPasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = request.UserId!.Value;

        await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);

        var result = await _identityService.SetInitialPasswordAsync(userId, request.Token, request.NewPassword, cancellationToken);
        if (!result.IsSuccess)
            return result;

        var employee = await _employeeRepository.GetForLoginByUserIdAsync(userId, cancellationToken)
            ?? throw new InvalidOperationException($"Login {userId} has no employee.");

        var roles = (await _identityService.GetLoginInfoAsync([userId], cancellationToken))[userId].Roles;

        await _notificationService.AddForRolesAsync(
            employee.TenantId,
            [EmployeeRoles.Administrator],
            $"{employee.FullName} ({string.Join(", ", roles)}) joined the team",
            $"/employees/{employee.Id}",
            cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Result.Success();
    }

    public async Task<Result<LoginResponse>> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        var credentials = await _identityService.CheckCredentialsAsync(
            request.Email, request.Password, cancellationToken);

        if (!credentials.IsSuccess)
            return credentials.Error!;

        var login = credentials.Value;

        var tenant = await _tenantRepository.GetByIdReadOnlyAsync(login.TenantId, cancellationToken);
        if (tenant is null || !tenant.IsActive)
            return AuthErrors.TenantSuspended; // safe to reveal: the password was correct

        var employee = await _employeeRepository.GetForLoginByUserIdAsync(login.UserId, cancellationToken);
        if (employee is null || !employee.IsActive)
            return AuthErrors.InvalidCredentials;

        var token = _tokenService.CreateAccessToken(
            new TokenSubject(login.UserId, employee.Id, tenant.Id, login.Roles));

        return new LoginResponse
        {
            AccessToken = token.Token,
            ExpiresAtUtc = token.ExpiresAtUtc
        };
    }

    // Tenant, login and employee are created together or not at all.
    public async Task<Result<RegisterDistributorResponse>> RegisterDistributorAsync(
        RegisterDistributorRequest request,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);

        var tenant = new Tenant
        {
            Name = request.BusinessName.Trim(),
            // The owner's email starts as the business email; Settings can change it.
            Email = request.Email.Trim(),
            AddressLine = request.AddressLine.Trim(),
            City = request.City.Trim(),
            State = request.State,
            PinCode = request.PinCode,
            TimeZoneId = request.TimeZoneId.Trim(),
            CreatedAtUtc = now
        };
        _tenantRepository.Add(tenant);

        // The login has a foreign key to the tenant, so save the tenant first.
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var login = await _identityService.CreateUserAsync(
            tenant.Id, request.Email, request.Password, EmployeeRoles.Administrator, cancellationToken);

        if (!login.IsSuccess)
            return login.Error!; // no commit, so the tenant is rolled back

        var employee = new Employee
        {
            TenantId = tenant.Id,
            UserId = login.Value,
            FullName = request.OwnerFullName.Trim(),
            Phone = request.OwnerPhone.NullIfBlank(),
            CreatedAtUtc = now
        };
        _employeeRepository.Add(employee);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new RegisterDistributorResponse
        {
            TenantId = tenant.Id,
            EmployeeId = employee.Id,
            UserId = login.Value
        };
    }
}
