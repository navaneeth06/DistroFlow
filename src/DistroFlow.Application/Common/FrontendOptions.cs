using System.ComponentModel.DataAnnotations;

namespace DistroFlow.Application.Common;

// Where the React app runs, so emails can link to its pages.
public sealed class FrontendOptions
{
    public const string SectionName = "Frontend";

    [Required]
    [Url]
    public string BaseUrl { get; init; } = string.Empty;
}
