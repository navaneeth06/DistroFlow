using DistroFlow.Application.Common;

namespace DistroFlow.Application.Errors;

public static class TenantErrors
{
    public static readonly Error NotFound = Error.NotFound("Tenant not found.");
}
