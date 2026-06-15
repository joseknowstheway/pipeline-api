using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using PipelineAPI.Data.Entities;
using PipelineAPI.Models.Auth;
using PipelineAPI.Options;
using PipelineAPI.Services.Interfaces;

namespace PipelineAPI.Services;

public class TokenService : ITokenService
{
    private readonly JwtOptions _jwt;
    public TokenService(IOptions<JwtOptions> jwt) => _jwt = jwt.Value;

    public AuthResponseDto GenerateToken(User user)
    {
        var expiresAt = DateTime.UtcNow.AddMinutes(_jwt.ExpiryMinutes);

        var claims = new[]
        {
            // Sub carries the user id — every authorized request reads this to
            // scope data to the caller.
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            // Jti gives each token a unique id (useful if revocation is added).
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _jwt.Issuer,
            claims: claims,
            expires: expiresAt,
            signingCredentials: creds);

        return new AuthResponseDto
        {
            Token = new JwtSecurityTokenHandler().WriteToken(token),
            ExpiresAt = expiresAt
        };
    }
}
