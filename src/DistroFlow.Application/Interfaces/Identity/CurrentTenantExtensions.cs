namespace DistroFlow.Application.Interfaces.Identity;

public static class CurrentTenantExtensions
{
    // Only for endpoints that require login. A missing tenant there is a bug, so fail loudly.
    public static Guid RequireTenantId(this ICurrentTenant currentTenant) =>
        currentTenant.TenantId
        ?? throw new InvalidOperationException("No current tenant. This endpoint must require an authenticated user.");
}
