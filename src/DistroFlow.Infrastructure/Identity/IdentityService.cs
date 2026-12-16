using DistroFlow.Application.Common;
using DistroFlow.Application.Errors;
using DistroFlow.Application.Interfaces.Identity;
using DistroFlow.Domain.Constants;
using DistroFlow.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace DistroFlow.Infrastructure.Identity;

public class IdentityService : IIdentityService
{
    private const string ActiveEmailIndex = "EmailIndex";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AppDbContext _dbContext;
    private readonly ILogger<IdentityService> _logger;

    public IdentityService(
        UserManager<ApplicationUser> userManager,
        AppDbContext dbContext,
        ILogger<IdentityService> logger)
    {
        _userManager = userManager;
        _dbContext = dbContext;
        _logger = logger;
    }

    public Task<Result<Guid>> CreateUserAsync(
        Guid tenantId,
        string email,
        string password,
        string role,
        CancellationToken cancellationToken = default) =>
        CreateAsync(tenantId, email, password, [role]);

    public Task<Result<Guid>> CreateInvitedUserAsync(
        Guid tenantId,
        string email,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken = default) =>
        CreateAsync(tenantId, email, password: null, roles);

    public async Task<string> GeneratePasswordSetupTokenAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await FindRequiredUserAsync(userId);

        // Tied to the security stamp, so it stops working once the password is set.
        return await _userManager.GeneratePasswordResetTokenAsync(user);
    }

    public async Task<Result> SetInitialPasswordAsync(
        Guid userId,
        string token,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());

        if (user is null || !user.IsActive || await _userManager.HasPasswordAsync(user))
            return AuthErrors.InvalidSetPasswordLink;

        var result = await _userManager.ResetPasswordAsync(user, token, newPassword);

        if (!result.Succeeded)
        {
            var invalidToken = result.Errors.Any(e => e.Code == _userManager.ErrorDescriber.InvalidToken().Code);

            return invalidToken
                ? AuthErrors.InvalidSetPasswordLink
                : Error.Validation("NewPassword", result.Errors.Select(e => e.Description));
        }

        // The link was emailed, so using it proves the employee owns the inbox.
        user.EmailConfirmed = true;
        EnsureSucceeded(await _userManager.UpdateAsync(user), "confirm email of", userId);

        return Result.Success();
    }

    public async Task ReplaceRolesAsync(
        Guid userId,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken = default)
    {
        var user = await FindRequiredUserAsync(userId);

        var current = await _userManager.GetRolesAsync(user);
        var toRemove = current.Except(roles).ToList();
        var toAdd = roles.Except(current).ToList();

        if (toRemove.Count > 0)
            EnsureSucceeded(await _userManager.RemoveFromRolesAsync(user, toRemove), "remove roles from", userId);

        if (toAdd.Count > 0)
            EnsureSucceeded(await _userManager.AddToRolesAsync(user, toAdd), "add roles to", userId);
    }

    public async Task<Result> SetLoginActiveAsync(
        Guid userId,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var user = await FindRequiredUserAsync(userId);

        if (user.IsActive == isActive)
            return Result.Success();

        user.IsActive = isActive;

        if (!isActive)
            await _userManager.UpdateSecurityStampAsync(user); // invalidates outstanding invite links

        try
        {
            EnsureSucceeded(await _userManager.UpdateAsync(user), "update", userId);
        }
        catch (DbUpdateException ex) when (IsActiveEmailViolation(ex))
        {
            _logger.LogWarning("Login {UserId} not reactivated: email already active on another account", userId);

            _dbContext.Entry(user).State = EntityState.Detached;
            return AuthErrors.EmailInUse;
        }

        return Result.Success();
    }

    public async Task DeleteUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await FindRequiredUserAsync(userId);
        EnsureSucceeded(await _userManager.DeleteAsync(user), "delete", userId);
    }

    public async Task<int> CountActiveAdministratorsAsync(
        Guid tenantId,
        CancellationToken cancellationToken = default)
    {
        var administrator = _userManager.NormalizeName(EmployeeRoles.Administrator);

        // Logins have no tenant query filter, so filter by tenant here.
        return await (
                from userRole in _dbContext.UserRoles
                join role in _dbContext.Roles on userRole.RoleId equals role.Id
                join user in _dbContext.Users on userRole.UserId equals user.Id
                where user.TenantId == tenantId
                      && user.IsActive
                      && role.NormalizedName == administrator
                select user.Id)
            .CountAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<StaffContact>> ListActiveStaffInRolesAsync(
        Guid tenantId,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken = default)
    {
        var normalizedRoles = roles.Select(r => _userManager.NormalizeName(r)).ToList();

        // Filtered by the tenant passed in, not the request's: set-password runs before login, with no tenant.
        return await (
                from user in _dbContext.Users
                join employee in _dbContext.Employees.IgnoreQueryFilters() on user.Id equals employee.UserId
                where user.TenantId == tenantId
                      && user.IsActive
                      && _dbContext.UserRoles.Any(ur => ur.UserId == user.Id
                          && _dbContext.Roles.Any(r => r.Id == ur.RoleId && normalizedRoles.Contains(r.NormalizedName!)))
                select new StaffContact(employee.Id, user.Email!))
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> HasPasswordAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await FindRequiredUserAsync(userId);
        return await _userManager.HasPasswordAsync(user);
    }

    public async Task<Result<VerifiedLogin>> CheckCredentialsAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = _userManager.NormalizeEmail(email.Trim());

        // The partial unique index allows at most one active account per email.
        var user = await _userManager.Users.SingleOrDefaultAsync(
            u => u.NormalizedEmail == normalizedEmail && u.IsActive,
            cancellationToken);

        if (user is null)
        {
            // Hash anyway so an unknown email takes as long as a wrong password.
            _userManager.PasswordHasher.HashPassword(new ApplicationUser(), password);
            return AuthErrors.InvalidCredentials;
        }

        if (await _userManager.IsLockedOutAsync(user))
        {
            _logger.LogWarning("Login rejected for locked-out user {UserId}", user.Id);
            return AuthErrors.InvalidCredentials;
        }

        if (!await _userManager.CheckPasswordAsync(user, password))
        {
            await _userManager.AccessFailedAsync(user);
            return AuthErrors.InvalidCredentials;
        }

        await _userManager.ResetAccessFailedCountAsync(user);

        var roles = await _userManager.GetRolesAsync(user);
        return new VerifiedLogin(user.Id, user.TenantId, roles.ToList());
    }

    public async Task<IReadOnlyDictionary<Guid, LoginInfo>> GetLoginInfoAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default)
    {
        if (userIds.Count == 0)
            return new Dictionary<Guid, LoginInfo>();

        var emails = await _dbContext.Users
            .AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .Select(u => new { u.Id, u.Email })
            .ToListAsync(cancellationToken);

        var roles = await (
                from userRole in _dbContext.UserRoles
                join role in _dbContext.Roles on userRole.RoleId equals role.Id
                where userIds.Contains(userRole.UserId)
                select new { userRole.UserId, role.Name })
            .ToListAsync(cancellationToken);

        var rolesByUser = roles
            .GroupBy(r => r.UserId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<string>)g.Select(r => r.Name!).Order().ToList());

        return emails.ToDictionary(
            u => u.Id,
            u => new LoginInfo(u.Email, rolesByUser.GetValueOrDefault(u.Id, [])));
    }

    private async Task<Result<Guid>> CreateAsync(
        Guid tenantId,
        string email,
        string? password,
        IReadOnlyCollection<string> roles)
    {
        var user = new ApplicationUser
        {
            TenantId = tenantId,
            Email = email.Trim()
        };

        // Identity requires a globally unique UserName; using the id lets the same email
        // exist in several tenants (only one of them active).
        user.UserName = user.Id.ToString();

        IdentityResult created;
        try
        {
            created = password is null
                ? await _userManager.CreateAsync(user)
                : await _userManager.CreateAsync(user, password);
        }
        catch (DbUpdateException ex) when (IsActiveEmailViolation(ex))
        {
            _logger.LogWarning("Login creation rejected for tenant {TenantId}: email already active", tenantId);

            // Otherwise the failed insert stays tracked and a later SaveChanges retries it.
            _dbContext.Entry(user).State = EntityState.Detached;
            return AuthErrors.EmailInUse;
        }

        if (!created.Succeeded)
            return Error.Validation("Password", created.Errors.Select(e => e.Description));

        EnsureSucceeded(await _userManager.AddToRolesAsync(user, roles), "assign roles to", user.Id);

        return user.Id;
    }

    private async Task<ApplicationUser> FindRequiredUserAsync(Guid userId) =>
        await _userManager.FindByIdAsync(userId.ToString())
        ?? throw new InvalidOperationException($"User {userId} not found.");

    // Identity reports failures as results; for these calls a failure is a bug.
    private static void EnsureSucceeded(IdentityResult result, string action, Guid userId)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Could not {action} user {userId}: {string.Join("; ", result.Errors.Select(e => e.Description))}");
        }
    }

    private static bool IsActiveEmailViolation(DbUpdateException ex) =>
        ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: ActiveEmailIndex
        };
}
