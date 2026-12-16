using System.ComponentModel.DataAnnotations;
using DistroFlow.Domain.Constants;

namespace DistroFlow.Application.Validators;

// Empty is left to [Required].
public class ValidIndianStateAttribute : ValidationAttribute
{
    public override bool IsValid(object? value) =>
        value is null || value is string state && IndianStates.All.Contains(state);

    public override string FormatErrorMessage(string name) =>
        $"{name} must be an Indian state or union territory.";
}
