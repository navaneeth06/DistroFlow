using DistroFlow.Application.Common;

namespace DistroFlow.Application.Errors;

public static class PriceListErrors
{
    public static readonly Error NotFound = Error.NotFound("Price list not found.");

    public static readonly Error NameInUse = Error.Conflict("Another price list already has this name.");

    public static readonly Error PriceChangedConcurrently =
        Error.Conflict("This price was set by someone else at the same time. Please try again.");
}
