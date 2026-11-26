namespace ClientPortal.Application.Common.Interfaces;

/// <summary>Issues signed JWT access tokens for authenticated users.</summary>
public interface ITokenService
{
    (string Token, DateTimeOffset ExpiresAt) CreateToken(
        string userId,
        string email,
        string displayName,
        IEnumerable<string> roles);
}
