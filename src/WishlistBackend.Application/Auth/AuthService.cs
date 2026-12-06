using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using WishlistBackend.Domain.Abstractions;
using WishlistBackend.Domain.Entities;

namespace WishlistBackend.Application.Auth;

/// <summary>
/// Admin authentication with lockout and Brevo-delivered OTP password resets.
/// OTP codes are single-use, attempt-capped and stored only as hashes.
/// </summary>
public sealed class AuthService : IAuthService
{
    private readonly IAdminRepository _admins;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _hasher;
    private readonly IJwtTokenService _jwt;
    private readonly IEmailSender _email;
    private readonly IClock _clock;
    private readonly AuthOptions _options;

    public AuthService(
        IAdminRepository admins,
        IUnitOfWork unitOfWork,
        IPasswordHasher hasher,
        IJwtTokenService jwt,
        IEmailSender email,
        IClock clock,
        AuthOptions options)
    {
        _admins = admins;
        _unitOfWork = unitOfWork;
        _hasher = hasher;
        _jwt = jwt;
        _email = email;
        _clock = clock;
        _options = options;
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var now = _clock.UtcNow;
        var admin = await _admins.GetByUsernameAsync(request.Username, ct);

        if (admin is null || admin.IsLockedOut(now) || !_hasher.Verify(request.Password, admin.PasswordHash))
        {
            if (admin is not null && !admin.IsLockedOut(now))
            {
                admin.RegisterFailure(_options.MaxFailedAttempts, now);
                _admins.Update(admin);
                await _unitOfWork.SaveChangesAsync(ct);
            }

            throw new Domain.Common.DomainException("Invalid username or password.");
        }

        admin.RegisterSuccess();
        _admins.Update(admin);

        var (refresh, refreshRaw) = CreateRefreshToken(admin.Id, now);
        await _admins.AddRefreshTokenAsync(refresh, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        var (token, expires) = _jwt.CreateToken(admin);
        return new LoginResponse(token, expires, refreshRaw, refresh.ExpiresAt);
    }

    public async Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken ct = default)
    {
        var admin = await _admins.GetByUsernameAsync(request.Username, ct);
        if (admin is null)
        {
            return; // Do not disclose whether the account exists.
        }

        var code = GenerateCode();
        var otp = new PasswordResetOtp
        {
            AdminUserId = admin.Id,
            CodeHash = Hash(code),
            ExpiresAt = _clock.UtcNow.Add(_options.OtpLifetime),
            CreatedAt = _clock.UtcNow,
        };

        await _admins.AddOtpAsync(otp, ct);
        await _unitOfWork.SaveChangesAsync(ct);
        await _email.SendOtpAsync(admin.Email, code, ct);
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct = default)
    {
        var admin = await _admins.GetByUsernameAsync(request.Username, ct)
            ?? throw new Domain.Common.DomainException("Invalid reset request.");

        var otp = await _admins.GetActiveOtpAsync(admin.Id, ct);
        if (otp is null || otp.Attempts >= _options.OtpMaxAttempts)
        {
            throw new Domain.Common.DomainException("Invalid or expired code.");
        }

        otp.Attempts++;
        if (otp.CodeHash != Hash(request.Code))
        {
            _admins.Update(admin);
            await _unitOfWork.SaveChangesAsync(ct);
            throw new Domain.Common.DomainException("Invalid or expired code.");
        }

        admin.PasswordHash = _hasher.Hash(request.NewPassword);
        admin.RegisterSuccess();
        otp.ConsumedAt = _clock.UtcNow;
        _admins.Update(admin);
        await _unitOfWork.SaveChangesAsync(ct);
    }

    public async Task<Guid> BootstrapAsync(BootstrapRequest request, CancellationToken ct = default)
    {
        if (await _admins.HasAnyAsync(ct))
        {
            throw new Domain.Common.DomainException("Admin is already bootstrapped.");
        }

        var now = _clock.UtcNow;
        var admin = new AdminUser
        {
            Username = request.Username,
            Email = request.Email,
            PasswordHash = _hasher.Hash(request.Password),
            UpdatedAt = now,
        };

        await _admins.AddAsync(admin, ct);
        await _unitOfWork.SaveChangesAsync(ct);
        return admin.Id;
    }

    public async Task<RefreshResponse> RefreshAsync(RefreshRequest request, CancellationToken ct = default)
    {
        var now = _clock.UtcNow;
        var stored = await _admins.GetRefreshTokenByHashAsync(Hash(request.RefreshToken), ct);
        if (stored is null || !stored.IsActive(now))
        {
            throw new Domain.Common.DomainException("Invalid refresh token.");
        }

        var admin = await _admins.GetByIdAsync(stored.AdminUserId, ct)
            ?? throw new Domain.Common.DomainException("Invalid refresh token.");

        // Rotate: revoke the presented token and issue a fresh one.
        stored.Revoke(now);
        _admins.UpdateRefreshToken(stored);

        var (refresh, refreshRaw) = CreateRefreshToken(admin.Id, now);
        await _admins.AddRefreshTokenAsync(refresh, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        var (token, expires) = _jwt.CreateToken(admin);
        return new RefreshResponse(token, expires, refreshRaw, refresh.ExpiresAt);
    }

    public async Task LogoutAsync(LogoutRequest request, CancellationToken ct = default)
    {
        var stored = await _admins.GetRefreshTokenByHashAsync(Hash(request.RefreshToken), ct);
        if (stored is null || stored.RevokedAt is not null)
        {
            return;
        }

        stored.Revoke(_clock.UtcNow);
        _admins.UpdateRefreshToken(stored);
        await _unitOfWork.SaveChangesAsync(ct);
    }

    private (RefreshToken Entity, string Raw) CreateRefreshToken(Guid adminId, DateTimeOffset now)
    {
        var raw = GenerateRefreshToken();
        var entity = new RefreshToken
        {
            AdminUserId = adminId,
            TokenHash = Hash(raw),
            CreatedAt = now,
            ExpiresAt = now.Add(_options.RefreshTokenLifetime),
        };

        return (entity, raw);
    }

    private static string GenerateRefreshToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(bytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }

    private static string GenerateCode()
    {
        var bytes = RandomNumberGenerator.GetBytes(4);
        var number = BitConverter.ToUInt32(bytes) % 1_000_000;
        return number.ToString("D6", CultureInfo.InvariantCulture);
    }

    private static string Hash(string value)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        return Convert.ToHexString(bytes);
    }
}