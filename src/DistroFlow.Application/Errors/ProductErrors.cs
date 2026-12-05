using DistroFlow.Application.Common;

namespace DistroFlow.Application.Errors;

public static class ProductErrors
{
    public static readonly Error NotFound = Error.NotFound("Product not found.");

    public static readonly Error SkuInUse = Error.Conflict("Another product already has this SKU.");

    public static readonly Error ImageMissing = Error.Validation("Choose an image to upload.");

    public static readonly Error ImageTooLarge = Error.Validation("The image must be 1 MB or smaller.");

    public static readonly Error ImageNotSupported = Error.Validation("The image must be a JPEG, PNG or WebP file.");
}
