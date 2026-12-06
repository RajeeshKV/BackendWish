using Microsoft.EntityFrameworkCore;
using WishlistBackend.Domain.Abstractions;
using WishlistBackend.Domain.Entities;

namespace WishlistBackend.Infrastructure.Persistence.Repositories;

/// <summary>EF Core repository for admins and password-reset OTPs.</summary>
public sealed class AdminRepository : IAdminRepository
{
    private readonly AppDbContext _db;

    public AdminRepository(AppDbContext db) => _db = db;

    public Task<AdminUser?> GetByUsernameAsync(string username, CancellationToken ct = default) =>
        _db.AdminUsers.FirstOrDefaultAsync(a => a.Username == username, ct);

    public Task<AdminUser?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        _db.AdminUsers.FirstOrDefaultAsync(a => a.Id == id, ct);

    public Task<bool> HasAnyAsync(CancellationToken ct = default) =>
        _db.AdminUsers.AnyAsync(ct);

    public async Task AddAsync(AdminUser admin, CancellationToken ct = default) =>
        await _db.AdminUsers.AddAsync(admin, ct);

    public Task<PasswordResetOtp?> GetActiveOtpAsync(Guid adminUserId, CancellationToken ct = default) =>
        _db.PasswordResetOtps
            .Where(o => o.AdminUserId == adminUserId && o.ConsumedAt == null && o.ExpiresAt > DateTimeOffset.UtcNow)
            .OrderByDescending(o => o.CreatedAt)
            .FirstOrDefaultAsync(ct);

    public async Task AddOtpAsync(PasswordResetOtp otp, CancellationToken ct = default) =>
        await _db.PasswordResetOtps.AddAsync(otp, ct);

    public async Task AddRefreshTokenAsync(RefreshToken token, CancellationToken ct = default) =>
        await _db.RefreshTokens.AddAsync(token, ct);

    public Task<RefreshToken?> GetRefreshTokenByHashAsync(string tokenHash, CancellationToken ct = default) =>
        _db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == tokenHash, ct);

    public void Update(AdminUser admin) => _db.AdminUsers.Update(admin);

    public void UpdateRefreshToken(RefreshToken token) => _db.RefreshTokens.Update(token);
}