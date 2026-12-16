# AGENTS.md

This file provides guidance to Codex (claude.ai/code) when working with code in this repository.

## Overview

SellWise is a multi-store retail POS / inventory / analytics web app, kept deliberately small as a portfolio project:

- **SellWise.Web**: ASP.NET Core 10 MVC (Razor, Bootstrap 5, Chart.js), EF Core 10 on SQL Server, ASP.NET Core Identity, QuestPDF.
- **SellWise.Tests**: xUnit tests.
  - `Unit/` runs the order logic against in-memory **SQLite** (not the EF InMemory provider), because it needs real transactions and `ExecuteUpdate`.
  - `Integration/` hosts the real app with `WebApplicationFactory<Program>` against a Testcontainers SQL Server, so it **requires Docker**. `SellWiseAppFactory` seeds two stores and three users. `BrowserExtensions` handles login and anti-forgery tokens.

## Commands

```bash
./scripts/start.ps1 | ./scripts/start.sh            # SQL Server container (sellwise-sql) + dotnet watch (:5000)
./scripts/reset-db.ps1 | ./scripts/reset-db.sh      # drop DB, migrate, reseed demo data

dotnet build SellWise.slnx
dotnet test SellWise.slnx                                   # all .NET tests (integration tests need Docker)
dotnet test SellWise.slnx --filter "FullyQualifiedName~Unit"   # unit tests only, no Docker
dotnet test SellWise.slnx --filter "FullyQualifiedName~OrderServiceTests.CreateOrder_MergesDuplicateLines"   # single test
# If the app is running via scripts/start.ps1, its Debug build is locked; add -c Release.

cd SellWise.Web
dotnet run                                  # Development: migrates + seeds demo data on first run
dotnet run --seed                           # migrate + seed, then exit
dotnet ef migrations add <Name>

docker compose up -d --build                # production stack; needs .env (see .env.example)
```

Local demo login: `admin@sellwise.com` / `Admin123!`. SQL Server: `sa` / `YourPass123!` on `localhost,1433`.

CI (`.github/workflows/ci.yml`) runs `dotnet test SellWise.slnx`.

## Architecture

### Store isolation and authorization
- Users belong to stores via `StoreMember` (key `StoreId`+`UserId`). There are two roles, in `Authorization/StoreRoles`: `owner` and `staff`.
- `BaseController.OnActionExecutionAsync` resolves the active store from session key `ActiveStoreId` and loads the membership once per request. If the session expired, it falls back to the user's first store. It then exposes `StoreId`, `Role` and `IsOwner`, and sets `ViewData["CurrentStoreRole"]` for views.
- Mark owner-only controllers/actions with `[OwnerOnly]`; `BaseController` enforces it (redirect, or 403 JSON for AJAX). Don't add per-action role checks.
- **There are no EF global query filters.** Every query on store-owned entities must filter `StoreId == StoreId`, including lookups by id.
- `AuthController` doesn't inherit `BaseController` (login/signup/store switching).

### Startup
`Program.cs` calls `Data/DatabaseInitializer`: it retries until SQL Server is up, creates the DB through `master`, runs migrations, then seeds the demo account if `DemoData` is enabled. That is always the case in Development; in production it needs `DemoData__Enabled=true` plus `DemoData__AdminPassword`. **Don't add `EnableRetryOnFailure`**: it conflicts with the explicit `BeginTransactionAsync` transactions in the services.

### Concurrency rules (keep these when changing services)
- **No read-modify-write on shared counters.** Stock, customer totals and order status change through conditional or atomic `ExecuteUpdateAsync`, e.g. `WHERE StockQuantity >= qty` or `WHERE Status = @old`. If 0 rows change, the request lost the race.
- **Idempotent checkout:** `Order.IdempotencyKey` is generated on GET `/Order/Create` and has a unique index; a repeat submit returns success.
- **Product edit:** uses optimistic concurrency on `Product.Version` (`IsConcurrencyToken`, bumped manually). It is deliberately not a rowversion, because stock updates would cause false conflicts.
- **Status changes:** must be allowed by `Models/OrderStatus.cs`.
- **Tests:** `SellWise.Tests/Integration/ConcurrencyTests.cs` fires parallel requests. If an order test shares one product across all requests, the product row lock serializes them and hides other races; use different products.

### Rate limiting
`Infrastructure/RateLimiting.cs` defines:
- a global per-user/IP token bucket;
- the `auth` policy, per IP, on login/signup POSTs;
- the `expensive` policy, per user, on `DashboardController`.

Limits are configured under `RateLimiting:*`. The test factory raises them; `RateLimitingTests` uses `WithWebHostBuilder` with low limits.

### Orders and stock (`Services/OrderService.cs`)
- Checkout merges duplicate product lines, then decrements stock with a conditional `ExecuteUpdateAsync(... StockQuantity >= qty)` inside a transaction. 0 rows updated means insufficient stock and the transaction rolls back.
- Stock only changes through sales, status changes and `RestockProductAsync` (an atomic increment). Product edit deliberately doesn't change stock.
- `cancelled`/`returned` don't count as sales (`OrderStatus.CountsAsSale`). Moving into or out of them adjusts stock and customer totals. Statuses are plain strings; walk-in orders use `OrderType = "offline"` and have no delivery charge.

### Other
- `AlertService.ScanAndGenerateAlertsAsync` derives low-stock alerts from current stock each time the Alerts page is visited.
- Views must not put user data inside inline JS strings. Pass it through `data-*` attributes (see `openRestockFromButton` in `_Layout.cshtml`). Query values that end up in inline JS (e.g. the dashboard `range`) are normalized to an allow-list in the controller.

### Deployment
`docker-compose.yml`: SQL Server and the web app on a private network behind Caddy (`Caddyfile`, `{$DOMAIN}`). Only Caddy publishes ports. The web app trusts `X-Forwarded-*` and persists Data Protection keys to the `sellwise-keys` volume (`DataProtection__KeysPath`). The Dockerfile honors `$PORT`.
