using WishlistBackend.Domain.Entities;

namespace WishlistBackend.Domain.Abstractions;

/// <summary>Persistence port for admin accounts and password-reset OTPs.</summary>
public interface IAdminRepository
{
    Task<AdminUser?> GetByUsernameAsync(string username, CancellationToken ct = default);

    Task<AdminUser?> GetByIdAsync(Guid id, CancellationToken ct = default);

    Task<bool> HasAnyAsync(CancellationToken ct = default);

    Task AddAsync(AdminUser admin, CancellationToken ct = default);

    Task<PasswordResetOtp?> GetActiveOtpAsync(Guid adminUserId, CancellationToken ct = default);

    Task AddOtpAsync(PasswordResetOtp otp, CancellationToken ct = default);

    Task AddRefreshTokenAsync(RefreshToken token, CancellationToken ct = default);

    Task<RefreshToken?> GetRefreshTokenByHashAsync(string tokenHash, CancellationToken ct = default);

    void Update(AdminUser admin);

    void UpdateRefreshToken(RefreshToken token);
}