# Implementation Plan: Expenses Landing Form

**Branch**: `001-expenses-landing-form` | **Date**: 2026-04-10 | **Spec**: [spec.md](spec.md)  
**Input**: Feature specification from `/specs/001-expenses-landing-form/spec.md`

## Summary

Build an ASP.NET Core web application that allows authenticated employees to submit expense reports. Each submission captures employee number, expense type, amount, currency, date, description, and an optional/required receipt file. Expenses are persisted in Azure SQL Database, synchronised to Dynamics 365 Finance via OData API, and routed through an in-app approval workflow. All approval actions produce an immutable audit log. A dedicated approver view and an admin re-sync view are included. Authentication and RBAC are enforced via Microsoft Entra ID. Unit tests cover all application services.

## Technical Context

**Language/Version**: C# 12 / .NET 8 LTS  
**Primary Dependencies**: ASP.NET Core 8 (Razor Pages), Entity Framework Core 8, Microsoft.Identity.Web 3.x, Azure.Storage.Blobs 12.x, Microsoft.Extensions.Http.Resilience 8.x, Swashbuckle.AspNetCore 6.x, xUnit 2.x, NSubstitute 5.x, FluentAssertions 6.x  
**Storage**: Azure SQL Database (production), SQLite in-memory (integration tests)  
**Testing**: xUnit + NSubstitute (mocking) + FluentAssertions — unit tests for all application services; EF Core integration tests for repositories  
**Target Platform**: Azure App Service (Linux, .NET 8 runtime)  
**Project Type**: Web application (ASP.NET Core back-end + Razor Pages UI)  
**Performance Goals**: API response p95 < 2 s; D365 sync within 5 s of submission (SC-013); approval audit log entry retrievable within 1 s of action (SC-011)  
**Constraints**: TLS 1.2+ enforced; Azure Key Vault for all secrets; Entra ID authentication mandatory; WCAG 2.1 AA; mobile-first responsive UI  
**Scale/Scope**: Single team; enterprise expense management for authenticated employees; up to ~10,000 expenses/month

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-checked after Phase 1 design — all gates pass.*

| Principle | Status | Notes |
|-----------|--------|-------|
| I. Clean Code | ✅ PASS | SRP enforced via 4-project layered architecture; `dotnet format` required |
| II. Responsive Design | ✅ PASS | Mobile-first CSS; Razor Pages; WCAG 2.1 AA; 44×44 px touch targets |
| III. Minimal Dependencies | ✅ PASS | All packages justified in Complexity Tracking below |
| IV. C# Best Practices | ✅ PASS | Async I/O throughout; nullable enabled; `init` setters; DI constructor injection |
| V. Mandatory Documentation | ✅ PASS | XML doc comments; Swagger/OpenAPI; README; ADRs in `docs/adr/`; CHANGELOG |
| VI. Data Protection & RBAC | ✅ PASS | Entra ID RBAC; TLS 1.2+; Key Vault; append-only audit log; no PII in logs |
| Tech Constraints | ✅ PASS | Azure SQL, Entra ID, Azure Blob, App Service, GitHub Actions — all Microsoft |

## Project Structure

### Documentation (this feature)

```text
specs/001-expenses-landing-form/
├── plan.md          ← this file
├── research.md      ← Phase 0
├── data-model.md    ← Phase 1
├── quickstart.md    ← Phase 1
├── contracts/
│   └── api.md       ← Phase 1
└── tasks.md         ← Phase 2 (/speckit.tasks)
```

### Source Code (repository root)

```text
src/
├── ExpenseApp.Domain/              # Entities, enums, value objects — no external deps
│   ├── Entities/
│   │   ├── Expense.cs
│   │   └── ApprovalLog.cs
│   ├── Enums/
│   │   ├── ExpenseSyncStatus.cs
│   │   ├── ExpenseApprovalStatus.cs
│   │   ├── ApprovalAction.cs
│   │   └── ApprovalOutcome.cs
│   └── ExpenseApp.Domain.csproj
│
├── ExpenseApp.Application/         # Use cases, interfaces, DTOs — depends on Domain only
│   ├── Interfaces/
│   │   ├── IExpenseRepository.cs
│   │   ├── IApprovalLogRepository.cs
│   │   ├── ID365ExpenseClient.cs
│   │   └── IReceiptStorageService.cs
│   ├── Services/
│   │   ├── ExpenseService.cs
│   │   ├── ApprovalService.cs
│   │   ├── AdminSyncService.cs
│   │   └── ReceiptValidator.cs
│   ├── DTOs/
│   │   ├── CreateExpenseRequest.cs
│   │   ├── ExpenseResponse.cs
│   │   ├── ApprovalResponse.cs
│   │   └── D365ExpenseRequest.cs
│   └── ExpenseApp.Application.csproj
│
├── ExpenseApp.Infrastructure/      # EF Core, D365 client, Blob Storage — depends on Application
│   ├── Persistence/
│   │   ├── AppDbContext.cs
│   │   ├── Migrations/
│   │   ├── Repositories/
│   │   │   ├── ExpenseRepository.cs
│   │   │   └── ApprovalLogRepository.cs
│   │   └── Configuration/
│   │       ├── ExpenseEntityConfiguration.cs
│   │       └── ApprovalLogEntityConfiguration.cs
│   ├── D365/
│   │   └── D365ExpenseClient.cs
│   ├── Storage/
│   │   └── AzureBlobReceiptStorageService.cs
│   ├── BackgroundServices/
│   │   └── D365SyncBackgroundService.cs
│   └── ExpenseApp.Infrastructure.csproj
│
└── ExpenseApp.Web/                 # ASP.NET Core host, Razor Pages UI, API controllers
    ├── Pages/
    │   ├── Expenses/
    │   │   ├── Index.cshtml
    │   │   └── Index.cshtml.cs
    │   ├── Approvals/
    │   │   ├── Index.cshtml
    │   │   └── Index.cshtml.cs
    │   └── Admin/
    │       ├── Sync.cshtml
    │       └── Sync.cshtml.cs
    ├── Controllers/Api/
    │   ├── ExpensesController.cs
    │   ├── ApprovalsController.cs
    │   ├── AdminSyncController.cs
    │   └── ConfigController.cs
    ├── wwwroot/css/site.css
    ├── appsettings.json
    ├── Program.cs
    └── ExpenseApp.Web.csproj

tests/
├── ExpenseApp.UnitTests/           # xUnit + NSubstitute: all Application services
│   ├── Services/
│   │   ├── ExpenseServiceTests.cs
│   │   ├── ApprovalServiceTests.cs
│   │   ├── AdminSyncServiceTests.cs
│   │   └── ReceiptValidatorTests.cs
│   └── ExpenseApp.UnitTests.csproj
│
└── ExpenseApp.IntegrationTests/    # EF Core + SQLite: repository layer
    ├── Repositories/
    │   ├── ExpenseRepositoryTests.cs
    │   └── ApprovalLogRepositoryTests.cs
    └── ExpenseApp.IntegrationTests.csproj

docs/
└── adr/
    ├── 0001-layered-architecture.md
    ├── 0002-azure-sql-as-primary-store.md
    ├── 0003-d365-odata-via-backend.md
    ├── 0004-swashbuckle-openapi.md
    └── 0005-append-only-audit-log.md
```

**Structure Decision**: Four `src/` projects following Clean Architecture (Domain → Application → Infrastructure → Web). Justified by: (1) D365 integration, Azure Blob, and EF Core together create a natural Infrastructure separation; (2) unit testing Application services requires interfaces independent of EF Core; (3) feature complexity (approval workflow, audit log, RBAC, background retry) warrants SRP at project level per Principle I.

## Complexity Tracking

| Dependency / Deviation | Why Needed | Simpler Alternative Rejected Because |
|------------------------|------------|--------------------------------------|
| `Microsoft.Identity.Web` | Entra ID OIDC/OAuth2 sign-in and token validation | No built-in ASP.NET Core package handles Entra ID without MSAL; manual token handling is a security risk |
| `Azure.Storage.Blobs` | Upload receipts to Azure Blob Storage; generate SAS URIs | No built-in .NET API for Azure Blob; this is the Microsoft-official client library |
| `Microsoft.Extensions.Http.Resilience` | Exponential back-off retry for D365 HTTP calls (FR-018) | Built-in `HttpClient` has no retry; this is the Microsoft-published Polly wrapper satisfying the MS-stack requirement |
| `Swashbuckle.AspNetCore` | Swagger UI + OpenAPI spec required by Principle V | `Microsoft.AspNetCore.OpenApi` (.NET 9 built-in) has no UI; .NET 8 LTS has no built-in Swagger UI. Swashbuckle is Microsoft-recommended for .NET 8 |
| `FluentAssertions` | Readable test assertions | xUnit `Assert` is verbose for domain object assertions; this is pre-approved by the constitution |
| `NSubstitute` | Mocking in unit tests | No built-in .NET mocking framework; pre-approved by the constitution |
| 4-project solution | Clean separation mandated by SRP (Principle I) | Single-project structure makes Application service unit testing require EF Core as a scoped dependency |
