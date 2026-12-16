namespace DistroFlow.Domain.Entities;

// Privacy (DPDP Act): keep only what identifies the actor on orders and audit entries.
// No Aadhaar, PAN, date of birth, address or bank details. The email lives on the login only.
public class Employee
{
    public const string AnonymisedName = "Former employee";

    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid TenantId { get; set; }

    public Tenant Tenant { get; set; } = null!;

    // Null after anonymisation, when the login is deleted.
    public Guid? UserId { get; set; }

    public string? EmployeeCode { get; set; }

    public string FullName { get; set; } = string.Empty;

    // E.164 format.
    public string? Phone { get; set; }

    public EmployeeStatus Status { get; private set; } = EmployeeStatus.Active;

    public DateTime? DeactivatedAtUtc { get; private set; }

    public DateTime? AnonymisedAtUtc { get; private set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public bool IsActive => Status == EmployeeStatus.Active;

    public void Deactivate(DateTime utcNow)
    {
        if (Status != EmployeeStatus.Active)
        {
            return;
        }

        Status = EmployeeStatus.Deactivated;
        DeactivatedAtUtc = utcNow;
        UpdatedAtUtc = utcNow;
    }

    public void UpdateProfile(string fullName, string? phone, string? employeeCode, DateTime utcNow)
    {
        if (Status == EmployeeStatus.Anonymised)
        {
            throw new InvalidOperationException("An anonymised employee cannot be edited.");
        }

        FullName = fullName;
        Phone = phone;
        EmployeeCode = employeeCode;
        UpdatedAtUtc = utcNow;
    }

    public void Reactivate(DateTime utcNow)
    {
        if (Status == EmployeeStatus.Anonymised)
        {
            throw new InvalidOperationException("An anonymised employee cannot be reactivated.");
        }

        if (Status == EmployeeStatus.Active)
        {
            return;
        }

        Status = EmployeeStatus.Active;
        DeactivatedAtUtc = null;
        UpdatedAtUtc = utcNow;
    }

    // Keeps the row so invoices and audit entries still point to "a former employee".
    // The caller must delete the login in the same transaction.
    public void Anonymise(DateTime utcNow)
    {
        if (Status == EmployeeStatus.Anonymised)
        {
            return;
        }

        // Erasing can't be undone, so it's always a separate step after the reversible deactivate.
        if (Status == EmployeeStatus.Active)
            throw new InvalidOperationException("Deactivate the employee before anonymising them.");

        Status = EmployeeStatus.Anonymised;
        AnonymisedAtUtc = utcNow;
        UpdatedAtUtc = utcNow;

        FullName = AnonymisedName;
        Phone = null;
        EmployeeCode = null;
        UserId = null;
    }
}
