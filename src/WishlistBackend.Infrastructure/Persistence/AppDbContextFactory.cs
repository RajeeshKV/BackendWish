using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace WishlistBackend.Infrastructure.Persistence;

/// <summary>Design-time factory so EF tools can build the context without the API host.</summary>
public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Port=5432;Database=wishlist;Username=wishlist;Password=wishlist")
            .Options;

        return new AppDbContext(options);
    }
}