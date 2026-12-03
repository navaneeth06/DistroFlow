namespace DistroFlow.Application.Common;

public static class AppClaimTypes
{
    public const string UserId = "sub";

    public const string EmployeeId = "employee_id";

    // The only trusted source of the current tenant.
    public const string TenantId = "tenant_id";

    public const string Role = "role";

    // Only in a retailer's link-session token.
    public const string RetailerId = "retailer_id";
}
