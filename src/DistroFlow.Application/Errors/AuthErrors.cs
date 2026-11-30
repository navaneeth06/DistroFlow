using DistroFlow.Application.Common;

namespace DistroFlow.Application.Errors;

public static class AuthErrors
{
    // Same answer for unknown email, wrong password and locked account, so it never reveals which emails exist.
    public static readonly Error InvalidCredentials = Error.Unauthorized("Invalid email or password.");

    public static readonly Error TenantSuspended =
        Error.Forbidden("This distributor account is suspended. Contact support.");

    public static readonly Error EmailInUse = Error.Conflict("This email can't be used right now.");

    public static readonly Error InvalidSetPasswordLink =
        Error.Validation("This link is invalid or has expired. Ask your administrator to resend the invite.");
}
