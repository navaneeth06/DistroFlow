using System.ComponentModel.DataAnnotations;

namespace DistroFlow.Application.Validators;

public class MaxTwoDecimalPlacesAttribute : ValidationAttribute
{
    public override bool IsValid(object? value) =>
        value is not decimal amount || decimal.Round(amount, 2) == amount;

    public override string FormatErrorMessage(string name) =>
        $"{name} can have at most 2 decimal places.";
}
