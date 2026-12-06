# Wishlist Backend

ASP.NET Core (net10.0) wishlist management API built with Clean Architecture,
PostgreSQL, in-memory cache-aside, JWT admin auth and Brevo OTP password resets.
Deployable to Render via Docker.

## Architecture

```
src/
  WishlistBackend.Domain          # Entities, ProductCode VO, enums, ports (no deps)
  WishlistBackend.Application     # Use cases (ProductService, AuthService), DTOs, validators
  WishlistBackend.Infrastructure  # EF Core, in-memory cache-aside + outbox, JWT, Brevo
  WishlistBackend.Api             # Minimal APIs, Program.cs composition root, Dockerfile
tests/
  WishlistBackend.UnitTests
  WishlistBackend.IntegrationTests
```

Dependencies point inward: `Api`/`Infrastructure` → `Application` → `Domain`.

## Prerequisites

- .NET SDK 10.0
- PostgreSQL 16+
- Docker (for Render-style container build)

## Local setup

1. Copy `.env.local` to your shell/loader and fill in real values (never commit it).
2. `dotnet restore`
3. `dotnet build`
4. `dotnet run --project src/WishlistBackend.Api`

Startup applies committed EF migrations before serving (default `Migration:Mode=ApplyAndRun`).

## Environment variables

| Variable | Purpose |
|---|---|
| `ConnectionStrings__Postgres` | PostgreSQL connection string |
| `Jwt__SigningKey` | JWT symmetric key (>= 32 chars) |
| `Jwt__Issuer` / `Jwt__Audience` | Token issuer/audience |
| `Brevo__ApiKey` | Brevo transactional email key |
| `Brevo__SenderEmail` / `Brevo__SenderName` | OTP sender identity |
| `Cache__Environment` | Cache namespace segment (e.g. `prod`) |
| `Cache__ProductTtl` | Safety-net TTL (default 5m) |
| `Cors__AllowedOrigins` | Comma-separated allowed frontend origins |
| `Migration__Mode` | `ApplyAndRun` / `ApplyOnly` / `Disabled` |
| `PORT` | HTTP bind port (Render provides) |

## API

| Method | Route | Auth |
|---|---|---|
| GET | `/api/products/?page=&size=&code=` | public |
| POST | `/api/admin/bootstrap` | public (one-time) |
| POST | `/api/admin/login` | public |
| POST | `/api/admin/refresh` | public (refresh token) |
| POST | `/api/admin/logout` | public (refresh token) |
| POST | `/api/admin/forgot-password` | public |
| POST | `/api/admin/reset-password` | public |
| GET | `/api/admin/products/` | JWT |
| POST/PUT/DELETE | `/api/admin/products/[/{id}]` | JWT |
| POST | `/api/admin/products/import` | JWT |
| GET | `/health/live`, `/health/ready` | public |
| GET/OPTIONS | `/health` | public |

Search: exact `code` matches first, then partial (`ILIKE %code%`), each `created_at DESC`, paginated.

## Caching & invalidation

- Cache-aside over a size-limited in-memory cache (single instance) with generation-fenced keys: `wishlist:{env}:product:v{version}:...`.
- Reads: authorize → canonical key → cache → single-flight per key → one projected `AsNoTracking` query → populate.
- Writes: commit DB + outbox in one transaction, then bump the in-memory version (fences all prior keys).
- `OutboxRelayService` re-applies any invalidation not yet delivered after a crash/restart.
- TTL bounds staleness; a restart clears the cache (cold reads) — acceptable for a single instance.

## Migrations & Render

- Migrations are reviewed and committed; never generated at runtime.
- `ApplyAndRun` (default), `ApplyOnly` (pre-deploy), `Disabled`.
- `render.yaml` provisions the web service + Postgres; secrets set via Render dashboard.
- Health check path: `/health/ready`; readiness fails until migrations succeed.

## Build & test

```
dotnet build
dotnet test
```