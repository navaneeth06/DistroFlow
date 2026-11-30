using Microsoft.AspNetCore.Identity;
using DistroFlow.Domain.Entities;

namespace DistroFlow.Infrastructure.Identity;

public class ApplicationUser : IdentityUser<Guid>
{
    public ApplicationUser()
    {
        Id = Guid.CreateVersion7();
    }

    public Guid TenantId { get; set; }

    public Tenant Tenant { get; set; } = null!;

    // Mirrors the employee's status so a partial unique index can enforce
    // "one active account per email" (an index can't look at another table).
    public bool IsActive { get; set; } = true;
}