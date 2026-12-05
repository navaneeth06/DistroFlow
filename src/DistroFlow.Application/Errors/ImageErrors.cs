using DistroFlow.Application.Common;

namespace DistroFlow.Application.Errors;

public static class ImageErrors
{
    public static readonly Error Missing = Error.Validation("Choose an image to upload.");

    public static readonly Error TooLarge = Error.Validation("The image must be 1 MB or smaller.");

    public static readonly Error NotSupported = Error.Validation("The image must be a JPEG, PNG or WebP file.");
}
