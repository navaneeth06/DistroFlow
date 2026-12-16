using System.ComponentModel.DataAnnotations;
using DistroFlow.Application.Validators;

namespace DistroFlow.Application.DTOs.Tenants;

public class UpdateTenantRequest
{
    [Required]
    [StringLength(200, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [EmailAddress]
    [StringLength(255)]
    public string? Email { get; set; }

    [Phone]
    [StringLength(20)]
    public string? Phone { get; set; }

    [Required]
    [StringLength(10, MinimumLength = 2)]
    public string InvoicePrefix { get; set; } = "INV";

    [Required]
    [StringLength(64)]
    [ValidTimeZone]
    public string TimeZoneId { get; set; } = "Asia/Kolkata";

    // No IsActive: suspending a distributor is a platform decision, not the distributor's.
}