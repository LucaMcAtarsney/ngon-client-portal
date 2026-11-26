using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ClientPortal.Infrastructure.Identity;
using Microsoft.Extensions.Options;
using Xunit;

namespace ClientPortal.Tests.Infrastructure;

public class TokenServiceTests
{
    private static TokenService CreateService() => new(Options.Create(new JwtOptions
    {
        Issuer = "test-issuer",
        Audience = "test-audience",
        Key = "unit-test-signing-key-at-least-32-bytes-long!",
        ExpiryMinutes = 30
    }));

    [Fact]
    public void CreateToken_embeds_identity_email_and_roles()
    {
        var service = CreateService();

        var (token, expiresAt) = service.CreateToken(
            "user-123", "jordan@acme.com", "Jordan", new[] { "Client", "Consultant" });

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        Assert.Equal("test-issuer", jwt.Issuer);
        Assert.Contains(jwt.Audiences, a => a == "test-audience");
        Assert.Equal("user-123", jwt.Claims.First(c => c.Type == ClaimTypes.NameIdentifier).Value);
        Assert.Equal("jordan@acme.com", jwt.Claims.First(c => c.Type == JwtRegisteredClaimNames.Email).Value);

        var roles = jwt.Claims.Where(c => c.Type == ClaimTypes.Role).Select(c => c.Value).ToList();
        Assert.Equal(new[] { "Client", "Consultant" }, roles);

        Assert.True(expiresAt > DateTimeOffset.UtcNow);
    }

    [Fact]
    public void CreateToken_sets_expiry_from_options()
    {
        var service = CreateService();

        var (_, expiresAt) = service.CreateToken("u", "e@e.com", "n", Array.Empty<string>());

        Assert.InRange(expiresAt, DateTimeOffset.UtcNow.AddMinutes(29), DateTimeOffset.UtcNow.AddMinutes(31));
    }
}
