using Xunit;

namespace WishlistBackend.IntegrationTests;

// TODO: Wire WebApplicationFactory + Testcontainers (Postgres/Redis) to assert:
//  - cold read populates cache, then 100 identical reads issue zero extra SELECTs
//  - create/update/delete bump the cache generation (invalidation)
//  - search returns exact-code matches before partial matches, each CreatedAt DESC
//  - /health/ready gates on successful migration
public sealed class IntegrationTestPlaceholder
{
    [Fact]
    public void Scaffold_IsPresent() => Assert.NotEqual(Guid.Empty, Guid.NewGuid());
}