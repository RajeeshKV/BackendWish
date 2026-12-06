namespace WishlistBackend.Application.Auth;

public sealed record LoginRequest(string Username, string Password);

public sealed record LoginResponse(
    string Token,
    DateTimeOffset ExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshExpiresAt);

public sealed record ForgotPasswordRequest(string Username);

public sealed record ResetPasswordRequest(string Username, string Code, string NewPassword);

public sealed record BootstrapRequest(string Username, string Email, string Password);

public sealed record RefreshRequest(string RefreshToken);

public sealed record RefreshResponse(
    string Token,
    DateTimeOffset ExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshExpiresAt);

public sealed record LogoutRequest(string RefreshToken);