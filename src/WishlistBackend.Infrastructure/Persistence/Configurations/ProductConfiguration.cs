using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WishlistBackend.Domain.Entities;
using WishlistBackend.Domain.ValueObjects;

namespace WishlistBackend.Infrastructure.Persistence.Configurations;

public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("products");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.ImageUrl).HasMaxLength(2048).IsRequired();
        builder.Property(p => p.Name).HasMaxLength(200).IsRequired();
        builder.Property(p => p.Url).HasMaxLength(2048).IsRequired();

        builder.Property(p => p.Code)
            .HasConversion(v => v.Value, v => ProductCode.Create(v))
            .HasMaxLength(ProductCode.MaxLength)
            .IsRequired();

        builder.Property(p => p.CreatedAt).IsRequired();
        builder.Property(p => p.UpdatedAt);

        builder.HasIndex(p => p.Code);
        builder.HasIndex(p => p.CreatedAt);
    }
}