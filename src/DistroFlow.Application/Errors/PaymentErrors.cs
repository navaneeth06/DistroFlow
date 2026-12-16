using DistroFlow.Application.Common;

namespace DistroFlow.Application.Errors;

public static class PaymentErrors
{
    public static readonly Error RetailerNotFound = Error.Validation("RetailerId", ["Retailer not found."]);

    public static Error MoreThanOutstanding(decimal outstanding) =>
        Error.Conflict(FormattableString.Invariant(
            $"Payment is more than the outstanding balance of {outstanding:0.00}."));
}
