namespace WishlistBackend.Domain.Enums;

/// <summary>
/// Startup migration behavior. Persisted/stable order must not change.
/// </summary>
public enum MigrationMode
{
    Disabled = 0,
    ApplyOnly = 1,
    ApplyAndRun = 2,
}