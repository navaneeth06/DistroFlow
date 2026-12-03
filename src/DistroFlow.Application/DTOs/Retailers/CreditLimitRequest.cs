using System.ComponentModel.DataAnnotations;
using DistroFlow.Application.Validators;

namespace DistroFlow.Application.DTOs.Retailers;

public class CreditLimitRequest
{
    // Nullable so a missing value fails [Required] instead of silently becoming 0.
    [Required]
    [Range(typeof(decimal), "0", "9999999999999999.99", ParseLimitsInInvariantCulture = true)]
    [MaxTwoDecimalPlaces]
    public decimal? CreditLimit { get; set; }
}
