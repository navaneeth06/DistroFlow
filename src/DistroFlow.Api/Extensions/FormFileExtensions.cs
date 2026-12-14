namespace DistroFlow.Api.Extensions;

public static class FormFileExtensions
{
    // A missing file becomes empty bytes, so the service reports it like any other bad upload.
    public static async Task<byte[]> ReadBytesAsync(this IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null)
            return [];

        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, cancellationToken);
        return buffer.ToArray();
    }
}
