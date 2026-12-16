# AGENTS.md

This file provides guidance to Codex (claude.ai/code) when working with code in this repository.

## Overview

SellWise is a multi-store retail POS / inventory / analytics web app, kept deliberately small as a portfolio project. It uses Clean Architecture:

- **SellWise.Domain**: entities, `OrderStatus`, `OrderType`, `ProductLimits`. No package references.
- **SellWise.Application**: CQRS commands/queries/handlers, DTOs, Result types, FluentValidation validators, repository/Unit-of-Work interfaces. Depends only on Domain.
- **SellWise.Infrastructure**: EF Core `AppDbContext` + configurations + migrations, aggregate repositories, Unit of Work, ASP.NET Core Identity, demo seeding, ADO.NET report reader, QuestPDF generator. Depends on Application + Domain.
- **SellWise.Web**: ASP.NET Core 10 MVC (Razor, Bootstrap 5, Chart.js), controllers, view models, mappings, authorization, rate limiting, Serilog and the composition root. Depends on Application + Infrastructure.
- **SellWise.Tests**: xUnit tests.
  - `Unit/` runs handlers/repositories against in-memory **SQLite** (not the EF InMemory provider), because it needs real transactions and `ExecuteUpdate`.
  - `Integration/` hosts the real app with `WebApplicationFactory<Program>` against a Testcontainers SQL Server, so it **requires Docker**. `SellWiseAppFactory` seeds two stores and three users. `BrowserExtensions` handles login and anti-forgery tokens.
  - `Architecture/` enforces the Clean Architecture dependency rule.

**Mediator:** the project uses **Cortex.Mediator** (free/MIT), not MediatR. Handlers implement
`ICommandHandler<,>` / `IQueryHandler<,>` and use `HandleAsync`. All requests return
`Result`/`Result<T>` from `SellWise.Application.Common.Models`.

## Commands

```bash
./scripts/start.ps1 | ./scripts/start.sh            # SQL Server container (sellwise-sql) + dotnet watch (:5000)
./scripts/reset-db.ps1 | ./scripts/reset-db.sh      # drop DB, migrate, reseed demo data

dotnet build SellWise.slnx
dotnet test SellWise.slnx                                   # all .NET tests (integration tests need Docker)
dotnet test SellWise.slnx --filter "FullyQualifiedName~Unit"   # unit tests only, no Docker
dotnet test SellWise.slnx --filter "FullyQualifiedName~OrderCommandHandlerTests.CreateOrder_MergesDuplicateLines"
# If the app is running via scripts/start.ps1, its Debug build is locked; add -c Release.

dotnet run --project SellWise.Web -- --seed         # migrate + seed, then exit
cd SellWise.Web && dotnet run                       # Development: migrates + seeds demo data on first run

# EF Core: context and migrations live in Infrastructure; Web is the startup project.
dotnet ef migrations add <Name> -p SellWise.Infrastructure -s SellWise.Web
dotnet ef database update -p SellWise.Infrastructure -s SellWise.Web

docker compose up -d --build                        # production stack; needs .env (see .env.example)
```

Local demo login: `admin@sellwise.com` / `Admin123!`. SQL Server: `sa` / `YourPass123!` on `localhost,1433`.

CI (`.github/workflows/ci.yml`) runs `dotnet test SellWise.slnx`.

## Architecture

### Store isolation and authorization
- Users belong to stores via `StoreMember` (key `StoreId`+`UserId`). There are two roles, in `SellWise.Domain.Security.StoreRoles`: `owner` and `staff`.
- `BaseController.OnActionExecutionAsync` sends `ResolveActiveStoreQuery` to resolve the active store from session key `ActiveStoreId`. If the session expired, the query falls back to the user's first store. It exposes `StoreId`, `Role`, `IsOwner`, `UserId`, and sets `ViewData["CurrentStoreRole"]` / `ViewData["ActiveStoreId"]`.
- `BaseController.OnResultExecutionAsync` sends `GetLayoutContextQuery` only for `ViewResult`s and puts the store switcher/unread-alert data in `ViewData`. Views never query the database.
- Mark owner-only controllers/actions with `[OwnerOnly]`; `BaseController` enforces it (redirect, or 403 JSON for AJAX). Don't add per-action role checks.
- **There are no EF global query filters.** Every repository method on store-owned entities takes `storeId` and filters `StoreId == storeId`, including lookups by id.
- `AuthController` doesn't inherit `BaseController` (login/signup/store switching).

### Startup
`Program.cs` is the composition root: it calls `AddApplication()` (Cortex.Mediator + FluentValidation + behaviors) and `AddInfrastructure(configuration)` (EF Core, Identity, repositories, readers, PDF, seeder), then `SellWise.Infrastructure.Persistence.DatabaseInitializer`. The initializer retries until SQL Server is up, creates the DB through `master`, runs migrations, then seeds the demo account if `DemoData` is enabled. That is always the case in Development; in production it needs `DemoData__Enabled=true` plus `DemoData__AdminPassword`. **Don't add `EnableRetryOnFailure`**: it conflicts with the explicit `BeginTransactionAsync` transactions in the handlers.

### Concurrency rules (keep these when changing handlers/repositories)
- **No read-modify-write on shared counters.** Stock, customer totals and order status change through conditional or atomic `ExecuteUpdateAsync` inside `IProductRepository`, `IOrderRepository`, `ICustomerRepository`, e.g. `WHERE StockQuantity >= qty` or `WHERE Status = @old`. If 0 rows change, the request lost the race.
- **Idempotent checkout:** `Order.IdempotencyKey` is generated on GET `/Order/Create` and has a unique index; a repeat submit returns success. `CreateOrderCommandHandler` catches `PersistenceException` from the Unit of Work and rechecks the key.
- **Product edit:** optimistic concurrency on `Product.Version`, implemented as an `UPDATE ... WHERE Version = @expected` in `ProductRepository.UpdateDetailsAsync`. It is deliberately not a rowversion, because stock updates would cause false conflicts.
- **Status changes:** must be allowed by `SellWise.Domain/Orders/OrderStatus.cs`. The repository uses compare-and-swap.
- **Tests:** `SellWise.Tests/Integration/ConcurrencyTests.cs` fires parallel requests. If an order test shares one product across all requests, the product row lock serializes them and hides other races; use different products.

### Identity
- `ApplicationUser : IdentityUser` lives in `SellWise.Infrastructure.Identity`; Domain `StoreMember` has only `UserId`.
- Application depends on `IIdentityService`; `IdentityService` wraps `UserManager`/`SignInManager`. Controllers never reference Identity types.
- `AddIdentity` and the cookie options are configured in `SellWise.Infrastructure/DependencyInjection.cs`.

### Rate limiting
`SellWise.Web/Infrastructure/RateLimiting.cs` defines:
- a global per-user/IP token bucket;
- the `auth` policy, per IP, on login/signup POSTs;
- the `expensive` policy, per user, on `DashboardController`.

Limits are configured under `RateLimiting:*`. The test factory raises them; `RateLimitingTests` uses `WithWebHostBuilder` with low limits.

### Orders and stock
- `SellWise.Application/Features/Orders/Commands/CreateOrderCommand.cs`: merges duplicate product lines, decrements stock with a conditional `ExecuteUpdateAsync(... StockQuantity >= qty)` inside a transaction, and rolls back on insufficient stock.
- Stock only changes through sales, status changes and `RestockProductCommand` (an atomic increment in `ProductRepository.TryRestockAsync`). Product edit deliberately doesn't change stock.
- `cancelled`/`returned` don't count as sales (`OrderStatus.CountsAsSale`). Moving into or out of them adjusts stock and customer totals.
- Statuses are plain strings; walk-in orders use `OrderType.Offline` and have no delivery charge.

### Other
- `SyncInventoryAlertsCommand` derives low-stock alerts from current stock each time the Alerts page is visited.
- Views must not put user data inside inline JS strings. Pass it through `data-*` attributes (see `openRestockFromButton` in `_Layout.cshtml`). Query values that end up in inline JS (e.g. the dashboard `range`) are normalized to an allow-list (`DashboardRange`) in Application.
- View models stay in `SellWise.Web/ViewModels`; DTO → view-model mapping is manual in `SellWise.Web/Mapping`.

### Deployment
`docker-compose.yml`: SQL Server and the web app on a private network behind Caddy (`Caddyfile`, `{$DOMAIN}`). Only Caddy publishes ports. The web app trusts `X-Forwarded-*` and persists Data Protection keys to the `sellwise-keys` volume (`DataProtection__KeysPath`). The Dockerfile honors `$PORT` and builds from the repository root (multi-project restore).
