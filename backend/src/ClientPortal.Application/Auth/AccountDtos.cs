using System.ComponentModel.DataAnnotations;

namespace ClientPortal.Application.Auth;

public record UpdateProfileRequest
{
    [Required, MaxLength(100)]
    public string DisplayName { get; init; } = string.Empty;

    [MaxLength(200)]
    public string? CompanyName { get; init; }
}

public record ChangePasswordRequest
{
    [Required]
    public string CurrentPassword { get; init; } = string.Empty;

    [Required, MinLength(8), MaxLength(128)]
    public string NewPassword { get; init; } = string.Empty;
}

public record ForgotPasswordRequest
{
    [Required, EmailAddress]
    public string Email { get; init; } = string.Empty;
}

public record ResetPasswordRequest
{
    [Required, EmailAddress]
    public string Email { get; init; } = string.Empty;

    [Required]
    public string Token { get; init; } = string.Empty;

    [Required, MinLength(8), MaxLength(128)]
    public string NewPassword { get; init; } = string.Empty;
}
