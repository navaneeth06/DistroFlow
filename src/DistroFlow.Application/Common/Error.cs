namespace DistroFlow.Application.Common;

public enum ErrorType
{
    Validation,
    Unauthorized,
    Forbidden,
    NotFound,
    Conflict
}

public sealed record Error(
    ErrorType Type,
    string Message,
    IReadOnlyDictionary<string, string[]>? FieldErrors = null)
{
    public static Error Validation(string message) => new(ErrorType.Validation, message);

    public static Error Validation(string field, IEnumerable<string> messages) =>
        new(ErrorType.Validation, "Validation failed.", new Dictionary<string, string[]> { [field] = messages.ToArray() });

    public static Error Unauthorized(string message) => new(ErrorType.Unauthorized, message);

    public static Error Forbidden(string message) => new(ErrorType.Forbidden, message);

    public static Error NotFound(string message) => new(ErrorType.NotFound, message);

    public static Error Conflict(string message) => new(ErrorType.Conflict, message);
}
