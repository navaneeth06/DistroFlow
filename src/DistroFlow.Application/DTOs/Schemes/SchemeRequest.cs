using System.ComponentModel.DataAnnotations;
using DistroFlow.Application.Validators;
using DistroFlow.Domain.Constants;

namespace DistroFlow.Application.DTOs.Schemes;

// Used for both create and update.
public class SchemeRequest : IValidatableObject
{
    [Required]
    [StringLength(200, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public Guid? ProductId { get; set; }

    [Required]
    [AllowedValues(SchemeTypes.BuyXGetYFree, SchemeTypes.VolumeDiscount)]
    public string Type { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int? BuyQuantity { get; set; }

    [Range(1, int.MaxValue)]
    public int? FreeQuantity { get; set; }

    [Range(1, int.MaxValue)]
    public int? MinQuantity { get; set; }

    [Range(typeof(decimal), "0.01", "100", ParseLimitsInInvariantCulture = true)]
    [MaxTwoDecimalPlaces]
    public decimal? DiscountPercent { get; set; }

    // DateTimeOffset so the client must send a time zone; stored as UTC.
    [Required]
    public DateTimeOffset? ValidFrom { get; set; }

    [Required]
    public DateTimeOffset? ValidTo { get; set; }

    // Runs after the attributes pass, for rules that compare fields.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Type == SchemeTypes.BuyXGetYFree)
        {
            if (BuyQuantity is null || FreeQuantity is null)
                yield return new ValidationResult(
                    "BuyQuantity and FreeQuantity are required.", [nameof(BuyQuantity), nameof(FreeQuantity)]);

            if (MinQuantity is not null || DiscountPercent is not null)
                yield return new ValidationResult(
                    "MinQuantity and DiscountPercent are only for a volume discount.",
                    [nameof(MinQuantity), nameof(DiscountPercent)]);
        }
        else
        {
            if (MinQuantity is null || DiscountPercent is null)
                yield return new ValidationResult(
                    "MinQuantity and DiscountPercent are required.", [nameof(MinQuantity), nameof(DiscountPercent)]);

            if (BuyQuantity is not null || FreeQuantity is not null)
                yield return new ValidationResult(
                    "BuyQuantity and FreeQuantity are only for buy X get Y free.",
                    [nameof(BuyQuantity), nameof(FreeQuantity)]);
        }

        if (ValidTo <= ValidFrom)
            yield return new ValidationResult("ValidTo must be after ValidFrom.", [nameof(ValidTo)]);
    }
}
