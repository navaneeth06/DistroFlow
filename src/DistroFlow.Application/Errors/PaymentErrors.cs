using DistroFlow.Application.Common;

namespace DistroFlow.Application.Errors;

public static class PaymentErrors
{
    public static readonly Error RetailerNotFound = Error.Validation("RetailerId", ["Retailer not found."]);
}
