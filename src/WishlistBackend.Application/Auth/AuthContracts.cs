namespace WishlistBackend.Application.Auth;

public sealed record LoginRequest(string Username, string Password);

public sealed record LoginResponse(string Token, DateTimeOffset ExpiresAt);

public sealed record ForgotPasswordRequest(string Username);

public sealed record ResetPasswordRequest(string Username, string Code, string NewPassword);

public sealed record BootstrapRequest(string Username, string Email, string Password);