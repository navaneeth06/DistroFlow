using System.ComponentModel.DataAnnotations;
using DistroFlow.Application.Validators;

namespace DistroFlow.Application.DTOs.Tenants;

public class UpdateTenantRequest
{
    [Required]
    [StringLength(200, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(255)]
    public string Email { get; set; } = string.Empty;

    [Phone]
    [StringLength(20)]
    public string? Phone { get; set; }

    [Required]
    [StringLength(200, MinimumLength = 3)]
    public string AddressLine { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string City { get; set; } = string.Empty;

    [Required]
    [ValidIndianState]
    public string State { get; set; } = string.Empty;

    [Required]
    [RegularExpression(@"^[1-9][0-9]{5}$", ErrorMessage = "PIN code must be 6 digits.")]
    public string PinCode { get; set; } = string.Empty;

    [Required]
    [StringLength(10, MinimumLength = 2)]
    public string InvoicePrefix { get; set; } = "INV";

    [Required]
    [StringLength(64)]
    [ValidTimeZone]
    public string TimeZoneId { get; set; } = "Asia/Kolkata";

    // No IsActive: suspending a distributor is a platform decision, not the distributor's.
}