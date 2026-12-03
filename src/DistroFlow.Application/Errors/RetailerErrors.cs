using DistroFlow.Application.Common;

namespace DistroFlow.Application.Errors;

public static class RetailerErrors
{
    public static readonly Error NotFound = Error.NotFound("Retailer not found.");

    public static readonly Error CodeInUse = Error.Conflict("Another retailer already has this code.");

    // 400, not 404: the bad id is in the request body, not the URL.
    public static readonly Error PriceListNotFound = Error.Validation("PriceListId", ["Price list not found."]);
}
