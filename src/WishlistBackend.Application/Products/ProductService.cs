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
/// Cache-aside orchestration for products. Reads are served from the in-memory
/// cache using generation-fenced keys; writes commit then bump the generation
/// (fencing all prior entries) and durably enqueue the invalidation via the outbox.
/// </summary>
public sealed class ProductService : IProductService
{
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> Gates = new();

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

        var version = await _cache.GetVersionAsync(ct);
        var key = code is null
            ? CacheKeys.ProductPage(_cacheOptions.Environment, version, page, size)
            : CacheKeys.ProductSearch(_cacheOptions.Environment, version, Hash(code), page, size);

        var (hit, cached) = await _cache.TryGetAsync<PagedResult<ProductDto>>(key, ct);
        if (hit && cached is not null)
        {
            return cached;
        }

        var gate = Gates.GetOrAdd(key, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(ct);
        try
        {
            var (reread, rereadValue) = await _cache.TryGetAsync<PagedResult<ProductDto>>(key, ct);
            if (reread && rereadValue is not null)
            {
                return rereadValue;
            }

            var (items, total) = await _products.GetPageAsync(page, size, code, ct);
            var result = new PagedResult<ProductDto>(
                items.Select(Map).ToList(), page, size, total);

            await _cache.SetAsync(key, result, _cacheOptions.ProductTtl, ct);
            return result;
        }
        finally
        {
            gate.Release();
            if (gate.CurrentCount == 1)
            {
                Gates.TryRemove(key, out _);
            }
        }
    }

    public async Task<ProductDto?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var version = await _cache.GetVersionAsync(ct);
        var key = CacheKeys.ProductById(_cacheOptions.Environment, version, id);

        var (hit, cached) = await _cache.TryGetAsync<ProductDto>(key, ct);
        if (hit && cached is not null)
        {
            return cached;
        }

        var product = await _products.GetByIdAsync(id, ct);
        if (product is null)
        {
            return null;
        }

        var dto = Map(product);
        await _cache.SetAsync(key, dto, _cacheOptions.ProductTtl, ct);
        return dto;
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

    private async Task CommitInvalidationAsync(CancellationToken ct)
    {
        await _unitOfWork.EnqueueInvalidationAsync(InvalidationType.ProductChanged, string.Empty, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        // Post-commit: fence all existing product keys and publish for other replicas.
        await _cache.BumpVersionAsync(ct);
    }

    private static ProductDto Map(Product p) =>
        new(p.Id, p.ImageUrl, p.Name, p.Url, p.Code.Value, p.CreatedAt, p.UpdatedAt);

    private static string Hash(string value)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        return Convert.ToHexString(bytes)[..16].ToLowerInvariant();
    }
}