namespace WishlistBackend.Application.Auth;

/// <summary>Authentication use cases: login and OTP-based password reset.</summary>
public interface IAuthService
{
    Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);

    Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken ct = default);

    Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct = default);

    Task<Guid> BootstrapAsync(BootstrapRequest request, CancellationToken ct = default);

    Task<RefreshResponse> RefreshAsync(RefreshRequest request, CancellationToken ct = default);

    Task LogoutAsync(LogoutRequest request, CancellationToken ct = default);
}