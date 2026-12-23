using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using WebApplication1.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using JwtRegisteredClaimNames = Microsoft.IdentityModel.JsonWebTokens.JwtRegisteredClaimNames;
using TokenOptions = WebApplication1.Models.Options.TokenOptions;

namespace WebApplication1.Service;

public class TokenService(IOptions<TokenOptions> tokenOptions, UserManager<AppUser> userManager, ILogger<TokenService> logger)
{
    private readonly TokenOptions _options = tokenOptions.Value;
    public async Task<string> GetTokenAsync(AppUser user)
    {
        var claims = new List<Claim>
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim("display_name", user.DisplayName),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        
        var userRoles = await userManager.GetRolesAsync(user);
        if (!userRoles.Any())
        {
            logger.LogError("No roles found");
        }
        foreach (var role in userRoles)
        {
            claims.Add(new Claim("role", role));
        }
        
        var key = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(_options.Key));
        var expiresAt = DateTime.UtcNow.AddMinutes(_options.ExpiresInMinutes);

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = expiresAt,
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256Signature),
            Issuer = _options.Issuer,
            Audience = _options.Audience,
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        logger.LogInformation("Token Generated");
        return tokenHandler.WriteToken(tokenHandler.CreateToken(tokenDescriptor));
    }
}