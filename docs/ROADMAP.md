# SellWise Roadmap & Tracking

Last updated: **2026-12-17**

This file tracks the work after the Clean Architecture refactor: credibility fixes,
the next useful POS features, engineering polish, and interview preparation.

---

## Current status

| Check | Status | Command | Result |
|---|---|---|---|
| Solution build | ✅ Pass | `dotnet build SellWise.slnx` | 0 warnings, 0 errors |
| Unit tests | ✅ Pass | `dotnet test SellWise.slnx --filter "FullyQualifiedName~Unit"` | 46 passed, 0 failed |
| Runtime smoke (local SQL) | ✅ Pass | `bash scripts/verify-runtime.sh` | 19 passed, 0 failed |
| EF model drift | ✅ Pass | `dotnet ef migrations has-pending-model-changes -p SellWise.Infrastructure -s SellWise.Web` | No changes |
| Full suite (unit + architecture + integration) | ✅ Pass | `dotnet test SellWise.slnx` | 79 passed, 0 failed (13s) |
| README screenshots | ⚠️ Pending | `docs/screenshots/` is empty | broken links removed |
| Live demo | ⬜ Not deployed | — | — |

### Local run note

The app is configured for a local SQL Server in
`SellWise.Web/appsettings.Development.json` (gitignored):

```text
Server=localhost\SQLEXPRESS;Database=SellWise;User Id=sa;Password=***;TrustServerCertificate=True;Encrypt=False;
```

Run it without Docker:

```bash
dotnet run --project SellWise.Web -- --seed   # create DB + migrations + demo data
dotnet run --project SellWise.Web             # serve http://localhost:5000
```

Do **not** use `scripts/start.ps1` / `start.sh` with local SQL Server; those scripts
start a Docker SQL Server. The integration tests still use Testcontainers and need Docker.

---

## 1. Credibility fixes (do before sharing with recruiters)

- [x] **Run the full integration suite after the refactor.**
  ```bash
  dotnet test SellWise.slnx
  ```
  The Testcontainers suite verifies tenant isolation, anti-forgery, rate limiting,
  12-request concurrency races, idempotency and double-cancel safety.
  **Result: 79/79 passed** (46 unit + 4 architecture + 29 integration).

- [x] **Update the resume test count.**
  `main.tex` now says **79** xUnit unit, architecture and integration tests.

- [ ] **Fix the README screenshots.**
  `README.md` references:
  - `docs/screenshots/dashboard.png`
  - `docs/screenshots/new-order.png`
  - `docs/screenshots/products.png`

  Add real screenshots/GIFs from the running app, or remove the image links. A broken
  image on the repository landing page is worse than no image.

- [x] **FluentValidation cleanup.** Removed the 11 validators, the FluentValidation packages,
  the validator registration and the validator tests. Validation now lives at the MVC boundary
  (DataAnnotations / `ModelState`) and in handler guard clauses. If the project later grows an
  API or background jobs, add a Cortex `ICommandPipelineBehavior` / `IQueryPipelineBehavior`
  and reintroduce FluentValidation at the application boundary.

- [ ] **Tighten tenant isolation in the repository abstraction.**
  The generic `IRepository<T, TKey>` exposes unscoped `GetById`/`GetAll` to Application.
  Handlers currently use only the store-scoped methods, but the abstraction allows a
  future handler to bypass `StoreId`. Make the generic base internal/protected and
  expose only store-scoped repository methods to Application.

- [ ] **Add a short demo path to the README.**
  Recruiters will not run Docker. A 60-second GIF or a live demo link showing login,
  dashboard, POS checkout and reports is the highest-value presentation fix.

---

## 2. Feature backlog

### P0 — Stock movement ledger + audit trail — ✅ Done

Every stock change writes an immutable row in the same transaction:

- [x] Entity `StockMovement`:
  `Id`, `StoreId`, `ProductId`, `Delta`, `Reason`
  (`opening`, `sale`, `restock`, `cancel`, `return`, `reopen`), `ReferenceId`,
  `UserId`, `BalanceAfter`, `CreatedAt`.
- [x] EF configuration, indexes (`StoreId, ProductId, CreatedAt`) and migration
  (`20261216195640_AddStockMovements`).
- [x] Write a movement in the same transaction as:
  - checkout decrement
  - restock increment
  - cancel/return restore
  - re-open decrement
- [x] Product “Stock history” page (`/Product/StockHistory/{id}`) with a History link.
- [x] Reconciliation: the page shows current stock, ledger balance and the difference.
- [x] Startup backfill adds an opening movement for existing/demo products.
- [x] Tests: rollback leaves no ledger rows; sale/cancel/opening/restock movements;
  parallel checkouts produce one movement per sold unit.

Why: answers “how do you know stock is correct?”, demonstrates auditability and
transaction boundaries, and pairs with the existing concurrency story.

### P0 — Profit, margin and inventory valuation report — ✅ Done

- [x] Gross revenue, COGS (using `OrderItem.CostPrice`), gross profit and margin %.
- [x] Inventory valuation at cost and at retail.
- [x] Dead stock / low-turnover products.
- [x] CSV export for the report table.
- [x] Tests for totals and date filtering.

Implemented as `IProfitReportReader` / `ProfitReportReader`, `GetProfitReportQuery`,
`ExportProfitReportCsvQuery`, the `/Report/Profit` page and `GET /Report/ExportProfitCsv`.
Cancelled and returned orders are excluded; the product margin table and dead-stock list
are computed from the same date window.

Why: small effort, high business value, uses data already stored.

### P1 — Purchase orders + suppliers

- [ ] `Supplier`, `PurchaseOrder`, `PurchaseOrderItem` entities.
- [ ] Status flow: draft → ordered → received → cancelled.
- [ ] Receiving increments stock (and writes a stock movement).
- [ ] Tests for receiving, cancellation and stock/ledger consistency.

Why: makes restocking realistic and shows domain modeling and multi-step workflows.

### P2 — Payments and returns

- [ ] Payment method (cash/card/mobile) and split payments.
- [ ] Refund/return records with partial returns.
- [ ] Restock returned items and adjust customer totals.
- [ ] Invoice shows payment breakdown.

### P2 — Barcode/keyboard-first POS

- [ ] Search by SKU/barcode; scanner input focus behavior.
- [ ] Keyboard shortcuts for add/remove/checkout.
- [ ] Empty/loading states.

### P2 — Identity completeness

- [ ] Email invitations instead of owner-created passwords.
- [ ] Password reset flow.
- [ ] Dev `IEmailSender` that logs messages instead of sending.

### P2 — Security headers / CSP

- [ ] Nonce-based Content-Security-Policy for the inline POS/dashboard scripts.
- [ ] `Permissions-Policy`, `X-Content-Type-Options`, `X-Frame-Options`,
  `Referrer-Policy` (some already present).
- [ ] Document the policy and how nonces are injected.

### P3 — Product variants

- [ ] Size/color variants for the fashion demo store.
- [ ] Variant-aware stock, SKU and POS selection.

Why: large schema/UI change; only after the ledger and reports are solid.

---

## 3. Engineering polish

- [x] **CI hardening.** Extended `.github/workflows/ci.yml`:
  - `dotnet build -c Release -warnaserror`
  - `dotnet format --verify-no-changes`
  - `dotnet list package --vulnerable --include-transitive`
  - `dotnet ef migrations has-pending-model-changes -p SellWise.Infrastructure -s SellWise.Web`
  - `dotnet test SellWise.slnx` with coverage collection and an uploaded artifact
  - `docker compose build`
  - Dependabot for NuGet and GitHub Actions updates

- [x] **Central package management.**
  Added `Directory.Packages.props`, `global.json` (SDK pin with roll-forward) and
  `.config/dotnet-tools.json` (local `dotnet-ef`). A bulk package upgrade recently
  added packages to `SellWise.Domain`, which broke the dependency rule and caused
  package-downgrade errors. CPM prevents that drift.

- [ ] **Health checks.**
  Add `/health` and `/health/ready`; add Docker healthchecks for the web container.
  Keep SQL Server’s existing healthcheck.

- [ ] **Structured logging and request correlation.**
  Serilog is already configured; add a request ID / correlation ID enricher and make
  sure command/query logs include it.

- [ ] **ADRs** (`docs/adr/`):
  - Why Clean Architecture / four projects
  - Why CQRS with Cortex.Mediator instead of MediatR
  - Why Result pattern; where validation lives (DataAnnotations + handler guards)
  - Why no EF global query filters; explicit `StoreId` scoping
  - Why optimistic concurrency with `Version` instead of `rowversion`
  - Why idempotency keys and compare-and-swap status changes

- [ ] **Diagrams.**
  Add Mermaid diagrams to the README or `docs/architecture.md`:
  - layer/dependency diagram
  - checkout sequence (controller → mediator → handler → repository → SQL)
  - concurrency/retry sequence for parallel cancels or checkouts

- [ ] **Live demo.**
  Deploy the Docker Compose stack (SQL Server + web + Caddy) to a small VPS or a
  supported PaaS, seed demo data, and expose a read-only demo account. Link it from the
  README and resume.

- [ ] **Coverage.**
  Collect coverage with coverlet, publish an HTML/cobertura artifact in CI, and add a
  badge. Set a modest threshold (e.g. 70–80%) rather than chasing 100%.

---

## 4. Interview preparation

Be able to explain each of these in 60–90 seconds:

- [ ] Why four projects, and which direction the dependencies point.
- [ ] A request flow: controller → Cortex mediator → handler → repository → Unit of Work.
- [ ] Why `Result<T>` for expected failures instead of exceptions.
- [ ] Why every query filters `StoreId` and why there are no global query filters.
- [ ] How overselling is prevented at the SQL level, and why read-then-write fails.
- [ ] How the idempotency key prevents duplicate orders.
- [ ] How compare-and-swap status updates restore stock exactly once under parallel cancels.
- [ ] Why `Product.Version` is a counter, not a `rowversion`.
- [ ] What changes at scale: distributed cache/rate limiting, background jobs,
  outbox/events, read replicas, observability, audit log.
- [ ] Honest limitations: UTC dates, no payments, no email invitations, in-memory rate
  limiting, no offline POS, CSP pending.

---

## 5. Suggested next 1–2 weeks

1. [x] Run the full integration suite; fix failures. **79/79 passed.**
2. [x] Update the resume test count. **79 tests in `main.tex`.**
3. [ ] Add README screenshots/GIFs and the live-demo link.
4. [x] Remove the unwired FluentValidation validators and packages.
5. [x] Implement the stock movement ledger + tests + stock-history page.
6. [x] Add gross margin / inventory valuation + CSV export.
7. [x] Harden CI with build, format, vulnerability audit, migration check, Docker build.
8. [x] Add `Directory.Packages.props` + `global.json`.
9. [ ] Write the ADRs and the checkout Mermaid diagram.
10. [ ] Record a short demo GIF and add a live demo link.

---

## Verification log

| Date | Build | Unit tests | Runtime smoke | Full suite | Notes |
|---|---|---|---|---|---|
| 2026-12-16 | 0 warnings / 0 errors | 44/44 | 16/16 on local SQLEXPRESS | pending | Clean Architecture refactor + Cortex 3.1.2 + Data/Contracts move |
| 2026-12-17 | 0 warnings / 0 errors | 39/39 | 16/16 (same run) | **72/72 (2m40s)** | FluentValidation removed, K&R formatting, package cleanup, full Testcontainers suite green, EF model check clean |
| 2026-12-17 | 0 warnings / 0 errors | 43/43 | 17/17 | **76/76 (11s)** | Stock movement ledger, migration, opening backfill (103 products), ledger tests, stock-history smoke, EF model check clean |
| 2026-12-17 | 0 warnings / 0 errors | 43/43 (Release) | 17/17 | **76/76 (14s)** | CI hardening + central package management verified: format clean, Release `-warnaserror` build, no vulnerable packages, no EF model drift |
| 2026-12-17 | 0 warnings / 0 errors | 46/46 (Release) | 19/19 | **79/79 (13s)** | Profit/margin + inventory valuation + dead stock + CSV export, runtime smoke covers `/Report/Profit` and the CSV download, format clean |
