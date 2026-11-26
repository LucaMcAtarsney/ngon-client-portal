using System.ComponentModel.DataAnnotations;

namespace ClientPortal.Application.Auth;

public record RegisterRequest
{
    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; init; } = string.Empty;

    [Required, MinLength(8), MaxLength(128)]
    public string Password { get; init; } = string.Empty;

    [Required, MaxLength(100)]
    public string DisplayName { get; init; } = string.Empty;

    [MaxLength(200)]
    public string? CompanyName { get; init; }
}

public record LoginRequest
{
    [Required, EmailAddress]
    public string Email { get; init; } = string.Empty;

    [Required]
    public string Password { get; init; } = string.Empty;
}

public record UserDto(
    string Id,
    string Email,
    string DisplayName,
    string? CompanyName,
    IReadOnlyList<string> Roles);

public record AuthResponse(string Token, DateTimeOffset ExpiresAt, UserDto User);
