namespace DistroFlow.Application.Interfaces.Identity;

public sealed record VerifiedLogin(Guid UserId, Guid TenantId, IReadOnlyList<string> Roles);
