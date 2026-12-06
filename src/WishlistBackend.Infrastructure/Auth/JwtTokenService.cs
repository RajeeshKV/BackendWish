using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using WishlistBackend.Domain.Abstractions;
using WishlistBackend.Domain.Entities;

namespace WishlistBackend.Infrastructure.Auth;

/// <summary>Issues symmetric-key signed JWTs carrying the admin identity and role.</summary>
public sealed class JwtTokenService : IJwtTokenService
{
    public const string RoleClaim = "role";
    public const string AdminRole = "Admin";

    private readonly JwtOptions _options;

    public JwtTokenService(JwtOptions options) => _options = options;

    public (string Token, DateTimeOffset ExpiresAt) CreateToken(AdminUser admin)
    {
        var now = DateTimeOffset.UtcNow;
        var expires = now.AddMinutes(_options.AccessTokenMinutes);

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expires.UtcDateTime,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey)),
                SecurityAlgorithms.HmacSha256),
            Claims = new Dictionary<string, object>
            {
                [ClaimTypes.NameIdentifier] = admin.Id.ToString(),
                [ClaimTypes.Name] = admin.Username,
                [RoleClaim] = AdminRole,
            },
        };

        var token = new JsonWebTokenHandler().CreateToken(descriptor);
        return (token, expires);
    }
}