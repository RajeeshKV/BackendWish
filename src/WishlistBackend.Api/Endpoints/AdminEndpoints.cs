using WishlistBackend.Application.Auth;

namespace WishlistBackend.Api.Endpoints;

/// <summary>Admin authentication and OTP-based password reset.</summary>
public static class AdminEndpoints
{
    public static void MapAdminEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/admin");

        group.MapPost("/bootstrap", async (
            BootstrapRequest request,
            IAuthService service,
            BootstrapRequestValidator validator,
            CancellationToken ct) =>
        {
            var validation = await validator.ValidateAsync(request, ct);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.ToDictionary());
            }

            try
            {
                var id = await service.BootstrapAsync(request, ct);
                return Results.Created($"/api/admin/bootstrap/{id}", new { id });
            }
            catch (Domain.Common.DomainException)
            {
                return Results.Conflict(new { message = "Admin is already bootstrapped." });
            }
        });

        group.MapPost("/login", async (
            LoginRequest request,
            IAuthService service,
            CancellationToken ct) =>
        {
            try
            {
                return Results.Ok(await service.LoginAsync(request, ct));
            }
            catch (Domain.Common.DomainException)
            {
                return Results.Unauthorized();
            }
        });

        group.MapPost("/refresh", async (
            RefreshRequest request,
            IAuthService service,
            CancellationToken ct) =>
        {
            try
            {
                return Results.Ok(await service.RefreshAsync(request, ct));
            }
            catch (Domain.Common.DomainException)
            {
                return Results.Unauthorized();
            }
        });

        group.MapPost("/logout", async (
            LogoutRequest request,
            IAuthService service,
            CancellationToken ct) =>
        {
            await service.LogoutAsync(request, ct);
            return Results.NoContent();
        });

        group.MapPost("/forgot-password", async (
            ForgotPasswordRequest request,
            IAuthService service,
            CancellationToken ct) =>
        {
            await service.ForgotPasswordAsync(request, ct);
            return Results.Accepted();
        });

        group.MapPost("/reset-password", async (
            ResetPasswordRequest request,
            IAuthService service,
            CancellationToken ct) =>
        {
            try
            {
                await service.ResetPasswordAsync(request, ct);
                return Results.NoContent();
            }
            catch (Domain.Common.DomainException)
            {
                return Results.BadRequest(new { message = "Invalid or expired code." });
            }
        });
    }
}