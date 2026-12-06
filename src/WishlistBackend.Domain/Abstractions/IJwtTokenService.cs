using WishlistBackend.Domain.Entities;

namespace WishlistBackend.Domain.Abstractions;

/// <summary>Issues signed JWTs for authenticated admins.</summary>
public interface IJwtTokenService
{
    (string Token, DateTimeOffset ExpiresAt) CreateToken(AdminUser admin);
}