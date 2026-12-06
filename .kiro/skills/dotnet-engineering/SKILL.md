---
name: dotnet-engineering
description: Implement and review C#, ASP.NET Core APIs, EF Core, SQL, authentication and backend architecture.
---
Inspect target framework and conventions. Prefer existing architecture over new layers. Use async I/O and cancellation tokens; validate input; authorize resources and tenants; use DTOs, ProblemDetails and parameterized queries. Keep secrets outside source. Use scoped DbContext, projections, AsNoTracking for reads, indexes based on query plans, avoid N+1 and unbounded queries. Use transactions for invariants and optimistic concurrency where needed. Invoke cache-first-dotnet for every data-access change. Review migrations for destructive changes; never run production migrations without approval. Build and test with existing tooling. Report failures and risks.
