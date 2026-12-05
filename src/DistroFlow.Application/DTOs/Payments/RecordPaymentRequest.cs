using System.ComponentModel.DataAnnotations;
using DistroFlow.Application.Validators;

namespace DistroFlow.Application.DTOs.Payments;

// Nullable so missing values fail [Required] instead of silently becoming 0 or an empty id.
public class RecordPaymentRequest
{
    [Required]
    public Guid? RetailerId { get; set; }

    [Required]
    [Range(typeof(decimal), "0.01", "9999999999999999.99", ParseLimitsInInvariantCulture = true)]
    [MaxTwoDecimalPlaces]
    public decimal? Amount { get; set; }

    [Required]
    public DateOnly? ReceivedOn { get; set; }

    [MaxLength(100)]
    public string? Reference { get; set; }
}
