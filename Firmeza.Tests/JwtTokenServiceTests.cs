using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Firmeza.Api.Infrastructure;
using Firmeza.Api.Services;
using Firmeza.Models;
using Microsoft.Extensions.Options;

namespace Firmeza.Tests;

public class JwtTokenServiceTests
{
    [Fact]
    public void CreateToken_AddsRoleClaims()
    {
        var service = new JwtTokenService(Options.Create(new JwtOptions
        {
            Issuer = "test-issuer",
            Audience = "test-audience",
            SigningKey = "0123456789abcdef0123456789abcdef",
            ExpirationMinutes = 60
        }));

        var user = new ApplicationUser
        {
            Id = "user-1",
            UserName = "user@firmeza.local",
            Email = "user@firmeza.local",
            FullName = "Usuario"
        };

        var (token, expiresAtUtc) = service.CreateToken(user, ["Cliente"]);

        Assert.False(string.IsNullOrWhiteSpace(token));
        Assert.True(expiresAtUtc > DateTime.UtcNow);

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
        Assert.Contains(jwt.Claims, claim => claim.Type == ClaimTypes.Role && claim.Value == "Cliente");
        Assert.Contains(jwt.Claims, claim => claim.Type == ClaimTypes.NameIdentifier && claim.Value == "user-1");
        Assert.Contains(jwt.Claims, claim => claim.Type == "full_name" && claim.Value == "Usuario");
    }
}
