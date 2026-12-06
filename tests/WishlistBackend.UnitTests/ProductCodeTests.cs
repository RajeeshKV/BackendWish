using WishlistBackend.Application.Caching;
using WishlistBackend.Domain.Common;
using WishlistBackend.Domain.ValueObjects;
using Xunit;

namespace WishlistBackend.UnitTests;

public sealed class ProductCodeTests
{
    [Fact]
    public void Create_NormalizesToUppercase()
    {
        var code = ProductCode.Create("kurti101");
        Assert.Equal("KURTI101", code.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("KURTI-101")]
    [InlineData("TOOLONGCODETOOLONGCODETOOLONGCODETOOLONGCODE")]
    public void Create_RejectsInvalid(string raw)
    {
        Assert.Throws<DomainException>(() => ProductCode.Create(raw));
    }

    [Fact]
    public void CacheKeys_EmbedVersionForFencing()
    {
        var key = CacheKeys.ProductPage("prod", version: 7, page: 2, size: 20);
        Assert.Equal("wishlist:prod:product:v7:list:2:20", key);
    }
}