using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WishlistBackend.Domain.Entities;

namespace WishlistBackend.Infrastructure.Persistence.Configurations;

public sealed class PasswordResetOtpConfiguration : IEntityTypeConfiguration<PasswordResetOtp>
{
    public void Configure(EntityTypeBuilder<PasswordResetOtp> builder)
    {
        builder.ToTable("password_reset_otps");
        builder.HasKey(o => o.Id);
        builder.Property(o => o.CodeHash).IsRequired();
        builder.HasIndex(o => new { o.AdminUserId, o.ConsumedAt });
        builder.HasOne<AdminUser>()
            .WithMany()
            .HasForeignKey(o => o.AdminUserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}