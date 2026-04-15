# Tasks: Expenses Landing Form

**Feature**: `001-expenses-landing-form`  
**Input**: [plan.md](plan.md), [spec.md](spec.md), [data-model.md](data-model.md), [contracts/api.md](contracts/api.md), [research.md](research.md), [quickstart.md](quickstart.md)  
**Tech stack**: C# 12 / .NET 8, ASP.NET Core (Razor Pages), EF Core 8, Azure SQL, Entra ID, Azure Blob, xUnit + NSubstitute + FluentAssertions

## Format: `[ID] [P?] [Story?] Description`

- **[P]**: Can run in parallel (independent files, no blocking dependencies)
- **[USn]**: Belongs to User Story n
- **Tests**: Included per plan.md — unit tests requested via `/speckit.plan`

---

## Phase 1: Setup

**Purpose**: Create the solution, project structure, and shared scaffolding required before any feature work begins.

- [X] T001 Create .NET 8 solution `ExpenseApp.sln` and four projects (`ExpenseApp.Domain`, `ExpenseApp.Application`, `ExpenseApp.Infrastructure`, `ExpenseApp.Web`) with `dotnet new` commands per plan.md project tree
- [X] T002 Add project-to-project references: Domain ← Application ← Infrastructure ← Web in all `.csproj` files
- [X] T003 [P] Add NuGet packages: `Microsoft.EntityFrameworkCore.SqlServer`, `Microsoft.EntityFrameworkCore.Tools` to `src/ExpenseApp.Infrastructure/ExpenseApp.Infrastructure.csproj`; `Microsoft.Identity.Web`, `Swashbuckle.AspNetCore` to `src/ExpenseApp.Web/ExpenseApp.Web.csproj`; `Azure.Storage.Blobs`, `Microsoft.Extensions.Http.Resilience`, `Microsoft.ApplicationInsights.AspNetCore` to `src/ExpenseApp.Infrastructure/ExpenseApp.Infrastructure.csproj`
- [X] T004 [P] Add test project NuGet packages: `xunit`, `xunit.runner.visualstudio`, `NSubstitute`, `FluentAssertions`, `Microsoft.EntityFrameworkCore.Sqlite` to `tests/ExpenseApp.UnitTests/` and `tests/ExpenseApp.IntegrationTests/`
- [X] T005 [P] Create `src/ExpenseApp.Web/appsettings.json` with sections: `AzureAd`, `ConnectionStrings`, `D365`, `BlobStorage`, `ExpenseTypes`, `Currencies`, `ReceiptThreshold`; create `appsettings.Development.json` stub

**Checkpoint**: Solution builds with `dotnet build` before any feature code is written.

---

## Phase 2: Foundational

**Purpose**: Domain model, database schema, auth, interfaces, and DI wiring that MUST be complete before any user story can be implemented.

**⚠️ CRITICAL**: No user story implementation can begin until this phase is complete.

- [X] T006 [P] Create domain enums `ExpenseSyncStatus`, `ExpenseApprovalStatus`, `ApprovalAction`, `ApprovalOutcome` in `src/ExpenseApp.Domain/Enums/` (four files, one enum each)
- [X] T007 [P] Create `Expense` entity with all properties and `init`-only setters in `src/ExpenseApp.Domain/Entities/Expense.cs` per data-model.md (Id, EmployeeNumber, ExpenseType, Amount, CurrencyCode, Date, Description, ReceiptStorageKey, SyncStatus, D365RecordId, IdempotencyKey, ApprovalStatus, CreatedByUserOid, CreatedAt, UpdatedAt)
- [X] T008 [P] Create `ApprovalLog` sealed record with `init`-only properties in `src/ExpenseApp.Domain/Entities/ApprovalLog.cs` (Id, ExpenseId, ApproverIdentity, ApproverRole, Action, RejectionReason, Timestamp, Outcome)
- [X] T009 [P] Create `ExpenseTypeConfig` and `CurrencyConfig` entities in `src/ExpenseApp.Domain/Entities/ExpenseTypeConfig.cs` and `CurrencyConfig.cs`
- [X] T010 Create application interfaces `IExpenseRepository`, `IApprovalLogRepository`, `ID365ExpenseClient`, `IReceiptStorageService` in `src/ExpenseApp.Application/Interfaces/` (one file each; `IApprovalLogRepository` exposes `AddAsync` and `GetByExpenseIdAsync` only — no update/delete)
- [X] T011 [P] Create DTOs `CreateExpenseRequest`, `ExpenseResponse`, `ApprovalResponse`, `D365ExpenseRequest` in `src/ExpenseApp.Application/DTOs/` (data annotations for validation on `CreateExpenseRequest`: required fields, amount range, string lengths)
- [X] T012 Create `AppDbContext` with `DbSet<Expense>`, `DbSet<ApprovalLog>`, `DbSet<ExpenseTypeConfig>`, `DbSet<CurrencyConfig>` in `src/ExpenseApp.Infrastructure/Persistence/AppDbContext.cs`
- [X] T013 [P] Create EF Core `IEntityTypeConfiguration` files `ExpenseEntityConfiguration.cs` and `ApprovalLogEntityConfiguration.cs` in `src/ExpenseApp.Infrastructure/Persistence/Configuration/` (IdempotencyKey unique index; date column types; decimal precision)
- [X] T014 Add EF Core `HasData` seed in a migration or `OnModelCreating` for `ExpenseTypeConfig` (Travel, Meals, Accommodation, Equipment, Other) and `CurrencyConfig` (USD, GBP, EUR, AUD) loaded from `IConfiguration` in `src/ExpenseApp.Infrastructure/Persistence/AppDbContext.cs`
- [X] T015 Create initial EF Core migration `InitialSchema` via `dotnet ef migrations add InitialSchema` and review generated SQL; add a SQL migration step to revoke `UPDATE` and `DELETE` on `dbo.ApprovalLogs` from the application DB login
- [X] T066 [P] Add `FailureReason` (`nvarchar(500) NULL`) and `LastD365AttemptAt` (`datetimeoffset NULL`) columns to the `Expense` entity in `src/ExpenseApp.Domain/Entities/Expense.cs`, update `ExpenseEntityConfiguration.cs`, create EF Core migration `AddExpenseFailureTracking`, and expose both fields in `ExpenseResponse` DTO in `src/ExpenseApp.Application/DTOs/ExpenseResponse.cs`
- [X] T016 Register `AppDbContext` with SQL Server provider, configure `Microsoft.Identity.Web` authentication, define RBAC policies (`Expense.Approve`, `Expense.Admin`) and register all services + repositories in `src/ExpenseApp.Web/Program.cs`
- [X] T017 [P] Configure Swashbuckle/OpenAPI with bearer token support and XML doc comments in `src/ExpenseApp.Web/Program.cs`; enable `<GenerateDocumentationFile>true</GenerateDocumentationFile>` in `ExpenseApp.Web.csproj`
- [X] T018 [P] Configure RFC 7807 Problem Details error handling: add `builder.Services.AddProblemDetails()` and `app.UseExceptionHandler()` with `ProblemDetailsFactory` in `src/ExpenseApp.Web/Program.cs`

**Checkpoint**: `dotnet ef database update` applies migration cleanly. `dotnet build` succeeds across all projects.

---

## Phase 3: User Story 1 — Enter a New Expense (Priority: P1) 🎯 **MVP**

**Goal**: An authenticated employee can fill in and submit the expense form. The expense is saved to Azure SQL and a receipt optionally uploaded to Azure Blob. The submitted expense appears in the list.

**Independent Test**: Sign in with a valid Entra ID account, fill in the expense form with all required fields and a valid receipt (if amount > threshold), submit, and verify the expense appears in the page list with correct values. No D365 connection required (US5 covers that separately).

### Unit Tests for User Story 1

- [X] T019 [P] [US1] Write unit tests for `ExpenseService.CreateAsync` covering: happy path save, receipt required above threshold, receipt upload failure → rollback, duplicate idempotency key → 409 in `tests/ExpenseApp.UnitTests/Services/ExpenseServiceTests.cs`
- [X] T020 [P] [US1] Write integration tests for `ExpenseRepository.AddAsync` and `ExpenseRepository.GetByUserOidAsync` using SQLite in-memory `AppDbContext` in `tests/ExpenseApp.IntegrationTests/Repositories/ExpenseRepositoryTests.cs`
- [X] T021 [P] [US1] Write unit tests for `ReceiptValidator` covering: valid JPEG/PNG/PDF pass, invalid type rejected, >5 MB rejected, missing receipt above threshold in `tests/ExpenseApp.UnitTests/Services/ReceiptValidatorTests.cs`

### Implementation for User Story 1

- [X] T022 [US1] Implement `ReceiptValidator` (file type, size, threshold check) in `src/ExpenseApp.Application/Services/ReceiptValidator.cs`
- [X] T023 [US1] Implement `AzureBlobReceiptStorageService` (upload to private container, return storage key; delete on rollback) in `src/ExpenseApp.Infrastructure/Storage/AzureBlobReceiptStorageService.cs`
- [X] T024 [US1] Implement `ExpenseRepository` (AddAsync, GetByIdAsync, GetByUserOidAsync paginated, UpdateAsync) in `src/ExpenseApp.Infrastructure/Persistence/Repositories/ExpenseRepository.cs`
- [X] T025 [US1] Implement `ExpenseService.CreateAsync` (validate, upload receipt, save to DB, set IdempotencyKey; D365 call is wired in T031) in `src/ExpenseApp.Application/Services/ExpenseService.cs`
- [X] T026 [US1] Implement `ExpensesController.PostAsync` (`[Authorize]`, multipart/form-data, bind to `CreateExpenseRequest`, call `ExpenseService`, return 201/202/400/409) in `src/ExpenseApp.Web/Controllers/Api/ExpensesController.cs`
- [X] T027 [US1] Create Razor Page `Pages/Expenses/Index.cshtml` with mobile-first expense entry form: employee number (read-only pre-populated), expense type (dropdown), amount, currency (dropdown), date, description (150 max + live counter), receipt file input; submit button with disable-on-click behaviour
- [X] T028 [US1] Create `Pages/Expenses/Index.cshtml.cs` page model: populate dropdown options on GET (expense types, currencies); bind and validate form on POST; call API; display success/error banner

**Checkpoint**: Authenticated user can submit an expense via the form. Expense is saved in Azure SQL. Receipt uploads to Azure Blob if attached. Expense appears in list after submission.

---

## Phase 4: User Story 5 — Create Expense in D365 Finance (Priority: P1)

**Goal**: On expense submission the back-end creates a corresponding record in D365 Finance via OData. Failures trigger retry and ultimately raise an alert. Admin can manually re-sync failed records.

**Independent Test**: Submit an expense with the D365 sandbox configured. Query `ExpenseReportLines` via the D365 OData API and confirm the record exists. Submit again with the same idempotency key and confirm no duplicate is created. Disconnect D365 and submit — confirm the expense saves as `D365SyncPending` and the UI shows an error banner.

### Unit Tests for User Story 5

- [X] T029 [P] [US5] Write unit tests for `D365ExpenseClient.CreateExpenseAsync` covering: successful POST returns D365RecordId, HTTP failure returns null and does not throw, idempotency key already present skips POST in `tests/ExpenseApp.UnitTests/Services/D365ExpenseClientTests.cs`
- [X] T030 [P] [US5] Write unit tests for `AdminSyncService.RetrySyncAsync` covering: successful re-sync updates status to D365Synced, failed re-sync leaves status D365SyncFailed, non-D365SyncFailed expense throws `InvalidOperationException` in `tests/ExpenseApp.UnitTests/Services/AdminSyncServiceTests.cs`

### Implementation for User Story 5

- [X] T031 [US5] Implement `D365ExpenseClient.CreateExpenseAsync` (OAuth2 client-credentials via MSAL, POST to `/data/ExpenseReportLines`, map `D365ExpenseRequest` fields, return D365 record ID) in `src/ExpenseApp.Infrastructure/D365/D365ExpenseClient.cs`
- [X] T032 [US5] Register `D365ExpenseClient` with `AddHttpClient<ID365ExpenseClient, D365ExpenseClient>().AddStandardResilienceHandler(...)` (5 retries, exponential, 30 s base, jitter) in `src/ExpenseApp.Web/Program.cs`
- [X] T033 [US5] Wire D365 call into `ExpenseService.CreateAsync`: after DB save, call `ID365ExpenseClient.CreateExpenseAsync`; on success set `SyncStatus = D365Synced` + `D365RecordId`; on failure set `SyncStatus = D365SyncPending`; update DB; return 202 with banner message in `src/ExpenseApp.Application/Services/ExpenseService.cs`
- [X] T034 [US5] Implement `D365SyncBackgroundService` (inherits `BackgroundService`, uses `PeriodicTimer` every 5 minutes, creates DI scope per iteration, queries `D365SyncPending` expenses, retries each, increments attempt counter, sets `D365SyncFailed` on exhaustion, calls `TelemetryClient.TrackEvent("D365_SYNC_FAILED", ...)`) in `src/ExpenseApp.Infrastructure/BackgroundServices/D365SyncBackgroundService.cs`
- [X] T035 [US5] Register `D365SyncBackgroundService` as a hosted service with `AddHostedService<D365SyncBackgroundService>()` in `src/ExpenseApp.Web/Program.cs`
- [X] T036 [US5] Implement `AdminSyncService.GetFailedAsync` and `AdminSyncService.RetrySyncAsync` (fetch `D365SyncFailed` list; re-call D365; on success update to `D365Synced` + set `D365RecordId`; clear `FailureReason`; write `ApprovalLog` entry with `Action = AdminSyncRetried`, admin OID as `ApproverIdentity`, expense ID, UTC timestamp, and `Outcome = Success` or `Denied`) in `src/ExpenseApp.Application/Services/AdminSyncService.cs`
- [X] T037 [US5] Implement `AdminSyncController` (`GET /api/admin/sync/failed` and `POST /api/admin/sync/{id}/retry`; `[Authorize(Policy = "Expense.Admin")]`) in `src/ExpenseApp.Web/Controllers/Api/AdminSyncController.cs`
- [X] T038 [US5] Create Razor Page `Pages/Admin/Sync.cshtml` + `Sync.cshtml.cs` (list of D365SyncFailed expenses with ID, employee number, amount, date, failure reason; per-row "Re-sync" button; restricted to `Expense.Admin` role)

**Checkpoint**: Expense submission calls D365 OData. Failures save as `D365SyncPending`. Background service retries automatically. Exhausted records show in admin re-sync view and can be manually retried.

---

## Phase 5: User Story 2 — View All Recorded Expenses (Priority: P2)

**Goal**: An authenticated employee can see all their previously submitted expenses listed in reverse chronological order on the landing page, with amount, currency, date, and status displayed.

**Independent Test**: Pre-load 3 expenses via `POST /api/expenses` with different dates. Load the expenses page and verify all 3 appear in newest-first order with correct amounts and currency codes. Remove all expenses and verify the empty-state message is shown.

### Unit Tests for User Story 2

- [X] T039 [P] [US2] Write unit tests for `ExpenseService.GetByUserAsync` covering: returns expenses newest-first, empty list returns empty (no exception), pagination parameters respected in `tests/ExpenseApp.UnitTests/Services/ExpenseServiceTests.cs`

### Implementation for User Story 2

- [X] T040 [US2] Implement `ExpenseService.GetByUserAsync` (paginated, ordered by `CreatedAt DESC`, scoped to caller's `CreatedByUserOid`) in `src/ExpenseApp.Application/Services/ExpenseService.cs`
- [X] T041 [US2] Implement `ExpensesController.GetAsync` (`GET /api/expenses`, `[Authorize]`, bind page/pageSize/status query params, return paginated `ExpenseResponse` list) in `src/ExpenseApp.Web/Controllers/Api/ExpensesController.cs`
- [X] T042 [US2] Implement `ConfigController` (`GET /api/config/expense-types` and `GET /api/config/currencies`; returns active items from DB; no auth required) in `src/ExpenseApp.Web/Controllers/Api/ConfigController.cs`
- [X] T043 [US2] Add expense list section to `Pages/Expenses/Index.cshtml`: on-load fetch from `GET /api/expenses`, render table/cards (reverse chronological, amount + currency code, date, sync status, approval status); render empty-state message when list is empty; display currency code alongside formatted amount per FR-027

**Checkpoint**: Loading the expenses page shows all previously submitted expenses newest-first, with currency codes. An empty-state message appears when there are no expenses.

---

## Phase 6: User Story 4 — Audit Log of Expense Approvals (Priority: P2)

**Goal**: Every approval action (approve / reject / denied attempt) generates an immutable, append-only audit log entry that persists in Azure SQL and cannot be updated or deleted by any application operation.

**Independent Test**: Trigger an approve action via `POST /api/approvals/{id}/approve`. Query `ApprovalLogs` directly in the DB and verify an entry exists with correct `ApproverIdentity` (OID), `Action = Approved`, `Outcome = Success`, UTC timestamp. Attempt an `UPDATE` on `dbo.ApprovalLogs` with the application DB login — confirm it is rejected with a permission error.

### Unit Tests for User Story 4

- [X] T044 [P] [US4] Write integration tests for `ApprovalLogRepository.AddAsync` (verify entry is saved, verify update/delete operations are absent from the interface) using SQLite in-memory in `tests/ExpenseApp.IntegrationTests/Repositories/ApprovalLogRepositoryTests.cs`

### Implementation for User Story 4

- [X] T045 [US4] Implement `ApprovalLogRepository` (`AddAsync` and `GetByExpenseIdAsync` only; no `Update`/`Delete` methods) in `src/ExpenseApp.Infrastructure/Persistence/Repositories/ApprovalLogRepository.cs`
- [X] T046 [US4] Add helper method `ApprovalService.WriteAuditLogAsync` that creates an `ApprovalLog` record and saves atomically within a DB transaction in `src/ExpenseApp.Application/Services/ApprovalService.cs`

**Checkpoint**: An approval action produces an audit log entry in `dbo.ApprovalLogs`. The DB login cannot update or delete the row. `ApprovalLogRepository` exposes no mutation methods.

---

## Phase 7: User Story 6 — Approver View: Review and Action Pending Expenses (Priority: P2)

**Goal**: A user with the `Expense.Approve` role can navigate to `/approvals`, see all pending expenses with full details and a receipt link, and approve or reject each expense. Every action atomically updates the expense status and writes an audit log entry.

**Independent Test**: Sign in as a user with `Expense.Approve` app role. Navigate to `/approvals`. Verify all `PendingApproval` expenses are listed with correct details. Click "Approve" on one expense — verify its `ApprovalStatus` changes to `Approved` and an audit log entry is written. Sign in as a user without the approver role and navigate to `/approvals` — confirm HTTP 403 and an audit log entry with `Outcome = Denied`.

### Unit Tests for User Story 6

- [X] T047 [P] [US6] Write unit tests for `ApprovalService.ApproveAsync` and `ApprovalService.RejectAsync` covering: approved expense updates status + writes audit log atomically, rejected expense with reason writes audit log with `RejectionReason`, unauthorised attempt writes `Denied` audit log and does not change expense status in `tests/ExpenseApp.UnitTests/Services/ApprovalServiceTests.cs`

### Implementation for User Story 6

- [X] T048 [US6] Implement `ApprovalService.GetPendingAsync` (returns all `PendingApproval` expenses with receipt SAS URL generated via `BlobSasBuilder` 15-min expiry) in `src/ExpenseApp.Application/Services/ApprovalService.cs`
- [X] T049 [US6] Implement `ApprovalService.ApproveAsync` (DB transaction: update `ApprovalStatus = Approved` + call `WriteAuditLogAsync`; fail both if either fails) in `src/ExpenseApp.Application/Services/ApprovalService.cs`
- [X] T050 [US6] Implement `ApprovalService.RejectAsync` (DB transaction: update `ApprovalStatus = Rejected` + call `WriteAuditLogAsync` with `RejectionReason`) in `src/ExpenseApp.Application/Services/ApprovalService.cs`
- [X] T051 [US6] Implement `ApprovalsController` (`GET /api/approvals`, `POST /api/approvals/{id}/approve`, `POST /api/approvals/{id}/reject`; `[Authorize(Policy = "Expense.Approve")]`) in `src/ExpenseApp.Web/Controllers/Api/ApprovalsController.cs`
- [X] T052 [US6] Create Razor Page `Pages/Approvals/Index.cshtml` + `Index.cshtml.cs` (list pending expenses with employee number, expense type, amount + currency, date, description, receipt preview/download link; Approve and Reject buttons; Reject modal with optional reason field max 500 chars; empty-state message; restricted to `Expense.Approve` role)

**Checkpoint**: Approver can view pending expenses, approve or reject them, and the result is reflected in the expense status and audit log. Non-approvers receive a 403.

---

## Phase 8: User Story 3 — Form Validation Feedback (Priority: P3)

**Goal**: Users who submit the expense form with missing or invalid data receive clear, inline field-level error messages so they can correct their inputs without losing data.

**Independent Test**: Submit the form with no fields filled — verify each required field shows an inline error. Enter a non-numeric amount — verify an inline amount error. Enter a receipt file >5 MB — verify the file is rejected immediately on selection with an inline error. Enter a valid receipt of incorrect type (e.g., `.exe`) — verify immediate rejection.

### Unit Tests for User Story 3

- [X] T053 [P] [US3] Write unit tests for `ReceiptValidator` edge cases: zero-byte file rejected, boundary 5 MB exactly accepted, 5 MB + 1 byte rejected, PDF accepted, `.exe` rejected in `tests/ExpenseApp.UnitTests/Services/ReceiptValidatorTests.cs`

### Implementation for User Story 3

- [X] T054 [US3] Add client-side inline validation to `Pages/Expenses/Index.cshtml`: HTML5 `required`, `min`, `max`, `maxlength`, `accept` attributes on all form fields; server-side `ModelState` error display tags adjacent to each field using Razor tag helpers
- [X] T055 [US3] Implement live character counter for description field (X/150) in `src/ExpenseApp.Web/wwwroot/js/expenses.js` using `input` event listener; counter turns red when approaching limit (>130 chars)
- [X] T056 [US3] Implement client-side receipt file validation in `src/ExpenseApp.Web/wwwroot/js/expenses.js`: `change` event on file input; reject invalid MIME type (JPEG/PNG/PDF); reject >5 MB; show inline error below file field; prevent form submit while invalid file selected
- [X] T057 [US3] Disable submit button immediately on valid form submission attempt; re-enable only after successful API response resets the form in `src/ExpenseApp.Web/wwwroot/js/expenses.js`
- [X] T058 [US3] Conditionally show/hide receipt field based on amount value and configured threshold: below threshold show "(Optional)", above threshold show "(Required)" indicator and enforce server-side validation in `src/ExpenseApp.Web/wwwroot/js/expenses.js`

**Checkpoint**: All required field validations display inline errors on failed submission. Receipt file is rejected client-side on selection if wrong type or too large. Duplicate submissions from double-click are prevented.

---

## Phase 9: Polish & Cross-Cutting Concerns

**Purpose**: Accessibility, documentation, CI pipeline, and XML docs to satisfy Constitution Principles I–VI.

- [X] T059 [P] Apply mobile-first responsive CSS to `src/ExpenseApp.Web/wwwroot/css/site.css`: breakpoints at 576 px, 768 px, 992 px, 1200 px; WCAG 2.1 AA colour contrast (≥ 4.5:1 for normal text); 44×44 px minimum touch targets on buttons; keyboard focus ring visible; form layout stacks vertically on mobile
- [X] T060 [P] Add XML doc comments (`/// <summary>`) to all public interfaces and service methods in `src/ExpenseApp.Application/Interfaces/` and `src/ExpenseApp.Application/Services/`; add `<CS1591>` warning-as-error to `ExpenseApp.Application.csproj` and `ExpenseApp.Domain.csproj`
- [X] T061 [P] Create `README.md` at repository root with: feature overview, prerequisites, quickstart reference, solution structure diagram, Entra ID app registration steps
- [X] T062 [P] Create `CHANGELOG.md` at repository root with initial entry: `## [1.0.0] — 2026-04-10 — Initial release of Expenses Landing Form`
- [X] T063 [P] Create ADR documents `docs/adr/0001-layered-architecture.md`, `0002-azure-sql-as-primary-store.md`, `0003-d365-odata-via-backend.md`, `0004-swashbuckle-openapi.md`, `0005-append-only-audit-log.md` per plan.md
- [X] T064 Create GitHub Actions CI workflow `.github/workflows/ci.yml`: trigger on push/PR to `001-expenses-landing-form`; steps: `dotnet restore`, `dotnet build --no-restore`, `dotnet format --verify-no-changes`, `dotnet test --no-build --verbosity normal`
- [X] T065 [P] Add `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` and `<Nullable>enable</Nullable>` to all four `.csproj` files; resolve any resulting compiler warnings

**Checkpoint**: CI pipeline passes on clean branch. `dotnet format --verify-no-changes` exits 0. `dotnet test` all tests green.

---

## Dependencies

```
Phase 1 (Setup)
    └── Phase 2 (Foundational)
            ├── Phase 3 (US1 P1) 🎯 MVP
            │       └── Phase 5 (US2 P2)
            │               └── Phase 8 (US3 P3)
            ├── Phase 4 (US5 P1)
            │       └── [admin re-sync tasks included in Phase 4]
            ├── Phase 6 (US4 P2)
            │       └── Phase 7 (US6 P2)
            └── Phase 9 (Polish)  ← can run after Phase 2

Cross-story dependencies:
  - T031 (D365 wire-up) depends on T025 (ExpenseService.CreateAsync outline from T025)
  - T046 (audit log write) must complete before T049/T050 (ApprovalService approve/reject)
  - T022 (ReceiptValidator) must complete before T024 (ExpenseService.CreateAsync)
```

---

## Parallel Execution Examples

**Within Phase 2** (all can proceed simultaneously after T001–T005):
- T006, T007, T008, T009 (domain classes) — independent files, no dependencies
- T010, T011 (interfaces + DTOs) — independent, only depend on T006–T009
- T013, T014 (EF config, seeds) — can follow T012 in parallel with each other
- T017, T018 (Swagger, error middleware) — independent of each other

**Within Phase 3** (after Phase 2 complete):
- T019, T020, T021 (unit/integration tests) — write in parallel before implementation
- T022, T023, T024 can be staged: T022 first, T023 in parallel with T022, T024 last

**Within Phase 4** (after Phase 3 T025 complete):
- T029, T030 (D365 + AdminSync unit tests) — parallel with each other
- T036, T037, T038 (AdminSyncService, controller, Razor page) — sequential as listed

**Within Phase 9** (fully parallelizable):
- T059, T060, T061, T062, T063, T065 — all independent files

---

## Implementation Strategy

**MVP Scope** (Phases 1–3): Solution scaffolding → domain + EF Core → expense form submission with receipt upload → expense list view. At the end of Phase 3 an authenticated user can submit and view expenses stored in Azure SQL. D365 integration is stubbed (returns `D365SyncPending` with a mock).

**Increment 2** (Phase 4): Real D365 OData integration, background retry, admin re-sync. After this phase, all sync status transitions work end-to-end.

**Increment 3** (Phases 5–7): Expense list API, configurable dropdowns, approval workflow with audit log. Feature is functionally complete.

**Increment 4** (Phases 8–9): Form validation polish, CI, documentation. Ready for code review and merge.

---

## Summary

| Phase | User Story | Priority | Task Count |
|-------|-----------|----------|------------|
| 1 | Setup | — | 5 |
| 2 | Foundational | — | 14 |
| 3 | US1 — Enter New Expense | P1 🎯 | 10 |
| 4 | US5 — D365 Finance Sync | P1 | 10 |
| 5 | US2 — View All Expenses | P2 | 5 |
| 6 | US4 — Audit Log | P2 | 3 |
| 7 | US6 — Approver View | P2 | 6 |
| 8 | US3 — Form Validation | P3 | 6 |
| 9 | Polish | — | 7 |
| **Total** | | | **66** |

**Format validation**: All 65 tasks follow `- [ ] [T###] [P?] [Story?] Description with file path` format. ✅
