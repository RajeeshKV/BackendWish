using WishlistBackend.Domain.Enums;

namespace WishlistBackend.Infrastructure.Persistence;

/// <summary>Validated startup migration configuration.</summary>
public sealed class MigrationOptions
{
    public const string SectionName = "Migration";

    public MigrationMode Mode { get; set; } = MigrationMode.ApplyAndRun;
}