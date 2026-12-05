using DistroFlow.Application.Errors;

namespace DistroFlow.Application.Common;

public static class ImageFiles
{
    public const int MaxBytes = 1024 * 1024;

    private static readonly byte[] JpegSignature = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    // The extension to save the file under, or why it was refused.
    public static Result<string> Check(byte[] content)
    {
        if (content.Length == 0)
            return ImageErrors.Missing;
        if (content.Length > MaxBytes)
            return ImageErrors.TooLarge;

        var extension = DetectExtension(content);
        if (extension is null)
            return ImageErrors.NotSupported;

        return extension;
    }

    // Reads the file's first bytes; the file name and Content-Type come from the client and can lie.
    // SVG is left out on purpose: it can carry scripts.
    public static string? DetectExtension(ReadOnlySpan<byte> content)
    {
        if (content.StartsWith(JpegSignature))
            return ".jpg";

        if (content.StartsWith(PngSignature))
            return ".png";

        if (content.Length >= 12 && content[..4].SequenceEqual("RIFF"u8) && content[8..12].SequenceEqual("WEBP"u8))
            return ".webp";

        return null;
    }
}
