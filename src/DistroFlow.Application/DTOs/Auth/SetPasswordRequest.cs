using System.ComponentModel.DataAnnotations;

namespace DistroFlow.Application.DTOs.Auth;

public class SetPasswordRequest
{
    [Required]
    public Guid? UserId { get; set; }

    [Required]
    [StringLength(2048)]
    public string Token { get; set; } = string.Empty;

    // Strength is checked by Identity's password policy.
    [Required]
    [StringLength(128)]
    public string NewPassword { get; set; } = string.Empty;
}
