namespace DistroFlow.Application.Common;

// Another request saved the same row after we loaded it. Keeps EF Core out of the Application layer.
public class ConcurrencyConflictException(Exception innerException)
    : Exception("The row was changed by another request.", innerException);
