using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WishlistBackend.Application.Auth;
using WishlistBackend.Application.Caching;
using WishlistBackend.Application.Products;

namespace WishlistBackend.Application;

/// <summary>Registers application services and validates application options.</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<CacheOptions>()
            .Bind(configuration.GetSection(CacheOptions.SectionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.Environment), "Cache:Environment is required.")
            .Validate(o => o.ProductTtl > TimeSpan.Zero, "Cache:ProductTtl must be positive.")
            .Validate(o => o.MaxPageSize is > 0 and <= 1000, "Cache:MaxPageSize must be 1..1000.")
            .ValidateOnStart();

        services.AddOptions<AuthOptions>()
            .Bind(configuration.GetSection(AuthOptions.SectionName))
            .Validate(o => o.MaxFailedAttempts > 0, "Auth:MaxFailedAttempts must be positive.")
            .Validate(o => o.OtpLifetime > TimeSpan.Zero, "Auth:OtpLifetime must be positive.")
            .ValidateOnStart();

        services.AddValidatorsFromAssemblyContaining<ProductInputValidator>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IAuthService, AuthService>();

        return services;
    }
}