namespace DistroFlow.Domain.Constants;

// Seeded by a migration; changing a name needs a new migration.
public static class EmployeeRoles
{
    public const string Administrator = "Administrator";
    public const string SalesStaff = "Sales Staff";
    public const string DispatchStaff = "Dispatch Staff";
    public const string Approver = "Approver";
    public const string AccountsStaff = "Accounts Staff";

    public static IReadOnlyList<string> All { get; } =
    [
        Administrator,
        SalesStaff,
        DispatchStaff,
        Approver,
        AccountsStaff
    ];
}
