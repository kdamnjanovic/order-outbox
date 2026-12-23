using Domain;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Infrastructure.Services;

public interface IJwtService
{
    string GenerateToken(ApplicationUser user, IList<string> roles);
}

public class JwtTokenService(SymmetricSecurityKey key) : IJwtService
{
    public string GenerateToken(ApplicationUser user, IList<string> roles)
    {
        var claims = new List<Claim> { new("sub", user.Id), new("email", user.Email!) };
        claims.AddRange(roles.Select(role => new Claim("role", role)));
        var token = new JwtSecurityToken("order-outbox", "shop-client", claims,
            expires: DateTime.UtcNow.AddMinutes(30),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
