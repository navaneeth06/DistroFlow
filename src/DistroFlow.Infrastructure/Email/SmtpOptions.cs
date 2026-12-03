using System.ComponentModel.DataAnnotations;

namespace DistroFlow.Infrastructure.Email;

// Development uses Mailpit (localhost:1025, UI on :8025). Production password: env var Smtp__Password.
public sealed class SmtpOptions
{
    public const string SectionName = "Smtp";

    [Required]
    public string Host { get; init; } = string.Empty;

    [Range(1, 65535)]
    public int Port { get; init; } = 587;

    // Off only for a local catcher such as Mailpit.
    public bool UseTls { get; init; } = true;

    public string? Username { get; init; }

    public string? Password { get; init; }

    [Required]
    [EmailAddress]
    public string FromAddress { get; init; } = string.Empty;

    [Required]
    public string FromName { get; init; } = string.Empty;
}
