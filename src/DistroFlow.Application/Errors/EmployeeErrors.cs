using DistroFlow.Application.Common;

namespace DistroFlow.Application.Errors;

public static class EmployeeErrors
{
    public static readonly Error NotFound = Error.NotFound("Employee not found.");

    public static readonly Error EmailInUse = Error.Conflict(
        "This email can't be used right now. If the person worked for another distributor, " +
        "ask them to check with their previous employer.");

    public static readonly Error EmployeeCodeInUse = Error.Conflict("Another employee already has this employee code.");

    public static readonly Error Anonymised =
        Error.Conflict("This employee's personal data was erased, so they can no longer be changed.");

    public static readonly Error DeactivateFirst =
        Error.Conflict("Deactivate this employee before erasing their personal data.");

    public static readonly Error LastAdministrator = Error.Conflict(
        "This is the last active Administrator. Make someone else an Administrator first.");

    public static readonly Error EmailTakenOnReactivate = Error.Conflict(
        "This employee's email is now in use by another account, so they can't be reactivated. " +
        "Invite them again with a different email.");

    public static readonly Error InviteAlreadyAccepted = Error.Conflict("This employee has already set a password.");

    public static readonly Error NotActive = Error.Conflict("Only active employees can be invited.");
}
