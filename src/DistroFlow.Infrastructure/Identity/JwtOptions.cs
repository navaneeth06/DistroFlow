using System.ComponentModel.DataAnnotations;

namespace DistroFlow.Infrastructure.Identity;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required]
    public string Issuer { get; init; } = string.Empty;

    [Required]
    public string Audience { get; init; } = string.Empty;

    // HMAC-SHA256 needs at least 256 bits.
    [Required]
    [MinLength(32)]
    public string SigningKey { get; init; } = string.Empty;

    // Short, because a token stays valid until it expires, even after deactivation.
    [Range(1, 1440)]
    public int AccessTokenMinutes { get; init; } = 30;
}
