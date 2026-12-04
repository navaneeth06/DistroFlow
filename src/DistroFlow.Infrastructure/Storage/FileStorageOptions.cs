using System.ComponentModel.DataAnnotations;

namespace DistroFlow.Infrastructure.Storage;

// A relative path is resolved from the API's content root. In Docker, point it at a volume.
public sealed class FileStorageOptions
{
    public const string SectionName = "FileStorage";

    [Required]
    public string RootPath { get; init; } = string.Empty;
}
