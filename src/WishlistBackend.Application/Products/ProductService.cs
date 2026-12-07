using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using WishlistBackend.Application.Caching;
using WishlistBackend.Application.Common;
using WishlistBackend.Domain.Abstractions;
using WishlistBackend.Domain.Entities;
using WishlistBackend.Domain.Enums;
using WishlistBackend.Domain.ValueObjects;

namespace WishlistBackend.Application.Products;

/// <summary>
/// Full in-memory cache of all products. Loads once from DB, then all
/// filtering (exact/partial code match) and pagination happens in-memory.
/// Cache is invalidated by bumping the version on any write.
/// </summary>
public sealed class ProductService : IProductService
{
    private static readonly SemaphoreSlim LoadGate = new(1, 1);

    private readonly IProductRepository _products;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cache;
    private readonly CacheOptions _cacheOptions;
    private readonly IClock _clock;

    public ProductService(
        IProductRepository products,
        IUnitOfWork unitOfWork,
        ICacheService cache,
        CacheOptions cacheOptions,
        IClock clock)
    {
        _products = products;
        _unitOfWork = unitOfWork;
        _cache = cache;
        _cacheOptions = cacheOptions;
        _clock = clock;
    }

    public async Task<PagedResult<ProductDto>> GetPageAsync(ProductQuery query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.Page);
        var size = Math.Clamp(query.Size, 1, _cacheOptions.MaxPageSize);
        var code = string.IsNullOrWhiteSpace(query.Code) ? null : query.Code.Trim().ToUpperInvariant();

        var allProducts = await GetAllProductsAsync(ct);
        var filtered = Filter(allProducts, code);
        var total = filtered.Count;
        var items = filtered
            .Skip((page - 1) * size)
            .Take(size)
            .Select(Map)
            .ToList();

        return new PagedResult<ProductDto>(items, page, size, total);
    }

    public async Task<ProductDto?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var allProducts = await GetAllProductsAsync(ct);
        var product = allProducts.FirstOrDefault(p => p.Id == id);
        return product is null ? null : Map(product);
    }

    public async Task<ProductDto> CreateAsync(ProductInput input, CancellationToken ct = default)
    {
        var product = new Product
        {
            ImageUrl = input.ImageUrl,
            Name = input.Name,
            Url = input.Url,
            Code = ProductCode.Create(input.Code),
            CreatedAt = _clock.UtcNow,
        };

        await _products.AddAsync(product, ct);
        await CommitInvalidationAsync(ct);
        return Map(product);
    }

    public async Task<IReadOnlyList<ProductDto>> ImportAsync(
        IReadOnlyList<ProductInput> inputs,
        CancellationToken ct = default)
    {
        var now = _clock.UtcNow;
        var products = inputs.Select(input => new Product
        {
            ImageUrl = input.ImageUrl,
            Name = input.Name,
            Url = input.Url,
            Code = ProductCode.Create(input.Code),
            CreatedAt = now,
        }).ToList();

        foreach (var product in products)
        {
            await _products.AddAsync(product, ct);
        }

        await CommitInvalidationAsync(ct);
        return products.Select(Map).ToList();
    }

    public async Task<ProductDto> UpdateAsync(Guid id, ProductInput input, CancellationToken ct = default)
    {
        var product = await _products.GetByIdAsync(id, ct)
            ?? throw new Domain.Common.DomainException("Product not found.");

        product.ApplyDetails(input.ImageUrl, input.Name, input.Url, ProductCode.Create(input.Code));
        _products.Update(product);
        await CommitInvalidationAsync(ct);
        return Map(product);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var product = await _products.GetByIdAsync(id, ct)
            ?? throw new Domain.Common.DomainException("Product not found.");

        _products.Remove(product);
        await CommitInvalidationAsync(ct);
    }

    private async Task<List<Product>> GetAllProductsAsync(CancellationToken ct)
    {
        var version = await _cache.GetVersionAsync(ct);
        var key = $"products:all:v{version}";

        var (hit, cached) = await _cache.TryGetAsync<List<Product>>(key, ct);
        if (hit && cached is not null)
        {
            return cached;
        }

        await LoadGate.WaitAsync(ct);
        try
        {
            // Re-check after acquiring the gate
            var (reread, rereadValue) = await _cache.TryGetAsync<List<Product>>(key, ct);
            if (reread && rereadValue is not null)
            {
                return rereadValue;
            }

            var all = (await _products.GetAllAsync(ct)).ToList();
            await _cache.SetAsync(key, all, _cacheOptions.ProductTtl, ct);
            return all;
        }
        finally
        {
            LoadGate.Release();
        }
    }

    private static List<Product> Filter(List<Product> all, string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return all.OrderByDescending(p => p.CreatedAt).ToList();
        }

        // Exact matches first, then partial, each group CreatedAt DESC
        return all
            .Where(p => p.Code.Value == code || p.Code.Value.Contains(code, StringComparison.OrdinalIgnoreCase))
            .OrderBy(p => p.Code.Value == code ? 0 : 1)
            .ThenByDescending(p => p.CreatedAt)
            .ToList();
    }

    private async Task CommitInvalidationAsync(CancellationToken ct)
    {
        await _unitOfWork.EnqueueInvalidationAsync(InvalidationType.ProductChanged, string.Empty, ct);
        await _unitOfWork.SaveChangesAsync(ct);
        await _cache.BumpVersionAsync(ct);
    }

    private static ProductDto Map(Product p) =>
        new(p.Id, p.ImageUrl, p.Name, p.Url, p.Code.Value, p.CreatedAt, p.UpdatedAt);
}