using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WishlistBackend.Domain.Entities;

namespace WishlistBackend.Infrastructure.Persistence.Configurations;

public sealed class InvalidationOutboxConfiguration : IEntityTypeConfiguration<InvalidationOutbox>
{
    public void Configure(EntityTypeBuilder<InvalidationOutbox> builder)
    {
        builder.ToTable("invalidation_outbox");
        builder.HasKey(o => o.Id);
        builder.Property(o => o.Type).HasConversion<int>().IsRequired();
        builder.Property(o => o.Payload).IsRequired();
        builder.HasIndex(o => o.DispatchedAt);
    }
}