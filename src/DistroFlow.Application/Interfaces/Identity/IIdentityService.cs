using DistroFlow.Application.Common;

namespace DistroFlow.Application.Interfaces.Identity;

// Keeps ASP.NET Core Identity out of the Application layer.
// Methods that change a login save immediately: wrap them in a transaction with related changes.
public interface IIdentityService
{
    Task<Result<Guid>> CreateUserAsync(
        Guid tenantId,
        string email,
        string password,
        string role,
        CancellationToken cancellationToken = default);

    // Invited users have no password yet; they set it from the emailed link.
    Task<Result<Guid>> CreateInvitedUserAsync(
        Guid tenantId,
        string email,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken = default);

    Task<string> GeneratePasswordSetupTokenAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    // First password only. Refuses accounts that already have one (this is not a password reset).
    Task<Result> SetInitialPasswordAsync(
        Guid userId,
        string token,
        string newPassword,
        CancellationToken cancellationToken = default);

    Task ReplaceRolesAsync(
        Guid userId,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken = default);

    // Deactivating frees the email for reuse and invalidates outstanding invite links.
    Task<Result> SetLoginActiveAsync(
        Guid userId,
        bool isActive,
        CancellationToken cancellationToken = default);

    // Removes the login with its email and password hash; the employee row stays.
    Task DeleteUserAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<int> CountActiveAdministratorsAsync(
        Guid tenantId,
        CancellationToken cancellationToken = default);

    // Active employees with at least one of the roles, each listed once.
    Task<IReadOnlyList<StaffContact>> ListActiveStaffInRolesAsync(
        Guid tenantId,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken = default);

    Task<bool> HasPasswordAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<Result<VerifiedLogin>> CheckCredentialsAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default);

    // Only pass ids of employees already loaded through the tenant filter.
    Task<IReadOnlyDictionary<Guid, LoginInfo>> GetLoginInfoAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default);
}
