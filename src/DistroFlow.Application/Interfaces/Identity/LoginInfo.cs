namespace DistroFlow.Application.Interfaces.Identity;

public sealed record LoginInfo(string? Email, IReadOnlyList<string> Roles);
