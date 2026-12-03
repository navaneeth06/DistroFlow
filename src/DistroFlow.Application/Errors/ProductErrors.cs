using DistroFlow.Application.Common;

namespace DistroFlow.Application.Errors;

public static class ProductErrors
{
    public static readonly Error NotFound = Error.NotFound("Product not found.");

    public static readonly Error SkuInUse = Error.Conflict("Another product already has this SKU.");
}
