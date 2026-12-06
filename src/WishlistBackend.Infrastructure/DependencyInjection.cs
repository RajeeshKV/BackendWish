using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WishlistBackend.Application.Caching;
using WishlistBackend.Domain.Abstractions;
using WishlistBackend.Infrastructure.Auth;
using WishlistBackend.Infrastructure.Caching;
using WishlistBackend.Infrastructure.Email;
using WishlistBackend.Infrastructure.Health;
using WishlistBackend.Infrastructure.Persistence;
using WishlistBackend.Infrastructure.Persistence.Repositories;
using WishlistBackend.Infrastructure.Time;

namespace WishlistBackend.Infrastructure;

/// <summary>Registers persistence, cache, auth and email infrastructure.</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Postgres")
            ?? throw new InvalidOperationException("ConnectionStrings:Postgres is missing.");

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IAdminRepository, AdminRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddOptions<MigrationOptions>()
            .Bind(configuration.GetSection(MigrationOptions.SectionName))
            .Validate(o => Enum.IsDefined(o.Mode), "Migration:Mode is invalid.")
            .ValidateOnStart();

        services.AddMemoryCache(options => options.SizeLimit = 10_000);
        services.AddSingleton<ICacheService, InMemoryCacheService>();
        services.AddHostedService<OutboxRelayService>();

        services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();
        services.AddSingleton<IClock, SystemClock>();

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .Validate(o => o.SigningKey is { Length: >= 32 }, "Jwt:SigningKey must be >= 32 chars.")
            .ValidateOnStart();

        services.AddSingleton<IJwtTokenService>(resolver =>
            new JwtTokenService(resolver.GetRequiredService<IOptions<JwtOptions>>().Value));

        services.AddOptions<BrevoOptions>()
            .Bind(configuration.GetSection(BrevoOptions.SectionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.ApiKey), "Brevo:ApiKey is required.")
            .Validate(o => !string.IsNullOrWhiteSpace(o.SenderEmail), "Brevo:SenderEmail is required.")
            .ValidateOnStart();

        services.AddHttpClient("brevo", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(10);
        });

        services.AddScoped<IEmailSender, BrevoEmailSender>();

        services.AddSingleton<DatabaseHealthService>();

        return services;
    }
}