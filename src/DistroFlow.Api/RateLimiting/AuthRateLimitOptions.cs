using System.ComponentModel.DataAnnotations;

namespace DistroFlow.Api.RateLimiting;

public class AuthRateLimitOptions
{
    public const string SectionName = "AuthRateLimit";
    public const string PolicyName = "auth";

    [Range(1, int.MaxValue)]
    public int PermitLimit { get; set; } = 10;

    [Range(1, int.MaxValue)]
    public int WindowSeconds { get; set; } = 60;
}
