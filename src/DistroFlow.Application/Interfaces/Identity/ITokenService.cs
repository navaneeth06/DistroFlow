namespace DistroFlow.Application.Interfaces.Identity;

public interface ITokenService
{
    AccessToken CreateAccessToken(TokenSubject subject);
}

public sealed record TokenSubject(
    Guid UserId,
    Guid EmployeeId,
    Guid TenantId,
    IReadOnlyCollection<string> Roles);

public sealed record AccessToken(string Token, DateTime ExpiresAtUtc);
