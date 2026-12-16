using System.ComponentModel.DataAnnotations;
using DistroFlow.Application.Validators;

namespace DistroFlow.Application.DTOs.Auth;

public class RegisterDistributorRequest
{
    [Required]
    [StringLength(200, MinimumLength = 2)]
    public string BusinessName { get; set; } = string.Empty;

    [Required]
    [StringLength(64)]
    [ValidTimeZone]
    public string TimeZoneId { get; set; } = "Asia/Kolkata";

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
    [StringLength(150, MinimumLength = 2)]
    public string OwnerFullName { get; set; } = string.Empty;

    [RegularExpression(@"^\+[1-9]\d{7,14}$",
        ErrorMessage = "Phone must be in E.164 format, e.g. +919876543210.")]
    public string? OwnerPhone { get; set; }

    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    // Strength is checked by Identity's password policy.
    [Required]
    [StringLength(128, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;
}
