using System.ComponentModel.DataAnnotations;

namespace DistroFlow.Application.Validators;

public class ValidTimeZoneAttribute : ValidationAttribute
{
    public override bool IsValid(object? value) =>
        value is string timeZoneId && TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out _);

    public override string FormatErrorMessage(string name) =>
        $"{name} must be a valid system timezone ID.";
}
