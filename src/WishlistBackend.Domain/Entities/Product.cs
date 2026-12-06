using WishlistBackend.Domain.ValueObjects;

namespace WishlistBackend.Domain.Entities;

/// <summary>A wishlist product managed by admins and browsed publicly.</summary>
public sealed class Product
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string ImageUrl { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public ProductCode Code { get; set; } = default!;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }

    public void ApplyDetails(string imageUrl, string name, string url, ProductCode code)
    {
        ImageUrl = imageUrl;
        Name = name;
        Url = url;
        Code = code;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}