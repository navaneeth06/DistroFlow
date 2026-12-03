using System.ComponentModel.DataAnnotations;
using DistroFlow.Domain.Entities;

namespace DistroFlow.Application.DTOs.Retailers;

// Used for both create and update. No credit limit here: only an approver sets it.
public class RetailerRequest
{
    [Required]
    [StringLength(20)]
    [RegularExpression(@"^[A-Za-z0-9-]+$", ErrorMessage = "Code may contain only letters, digits and '-'.")]
    public string Code { get; set; } = string.Empty;

    [Required]
    [StringLength(200, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [RegularExpression(@"^\+[1-9]\d{7,14}$",
        ErrorMessage = "Phone must be in E.164 format, e.g. +919876543210.")]
    public string Phone { get; set; } = string.Empty;

    [EmailAddress]
    [StringLength(256)]
    public string? Email { get; set; }

    [StringLength(500)]
    public string? Address { get; set; }

    // Nullable so a missing value fails [Required] instead of becoming Guid.Empty.
    [Required]
    public Guid? PriceListId { get; set; }

    [Range(0, Retailer.MaxPaymentTermsDays)]
    public int PaymentTermsDays { get; set; }
}
