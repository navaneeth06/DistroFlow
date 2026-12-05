using System.ComponentModel.DataAnnotations;

namespace DistroFlow.Application.DTOs.Reports;

// ?from=2026-12-01&to=2026-12-31, both days included, in the distributor's time zone.
public class SalesReportRequest : IValidatableObject
{
    [Required]
    public DateOnly? From { get; set; }

    [Required]
    public DateOnly? To { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (From > To)
            yield return new ValidationResult("From must be on or before To.", [nameof(From), nameof(To)]);
    }
}
