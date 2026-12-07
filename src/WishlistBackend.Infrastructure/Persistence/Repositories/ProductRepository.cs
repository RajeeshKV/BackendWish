using Microsoft.EntityFrameworkCore;
using WishlistBackend.Domain.Abstractions;
using WishlistBackend.Domain.Entities;

namespace WishlistBackend.Infrastructure.Persistence.Repositories;

/// <summary>EF Core product repository. Reads are no-tracking and projected by callers.</summary>
public sealed class ProductRepository : IProductRepository
{
    private readonly AppDbContext _db;

    public ProductRepository(AppDbContext db) => _db = db;

    public Task<Product?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        _db.Products.FirstOrDefaultAsync(p => p.Id == id, ct);

    public Task<List<Product>> GetAllAsync(CancellationToken ct = default) =>
        _db.Products.AsNoTracking().ToListAsync(ct);

    public async Task AddAsync(Product product, CancellationToken ct = default) =>
        await _db.Products.AddAsync(product, ct);

    public void Update(Product product) => _db.Products.Update(product);

    public void Remove(Product product) => _db.Products.Remove(product);
}