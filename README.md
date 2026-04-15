# Expense App

## Overview
A mobile-first expense management application built with ASP.NET Core Razor Pages, EF Core, Microsoft Entra ID, Azure Blob Storage, and Dynamics 365 Finance (OData).

## Features
- **FR-001–FR-027**: Expense form submission with receipt upload, D365 sync, approval workflow with audit log, admin re-sync UI.
- **Authentication**: Microsoft Entra ID via Microsoft.Identity.Web (RBAC roles: `Expense.Approve`, `Expense.Admin`).
- **API**: REST endpoints under `/api/expenses`, `/api/approvals`, `/api/admin/sync`, `/api/config`.
- **Audit**: Immutable append-only `ApprovalLogs` table (REVOKE UPDATE/DELETE at DB level).

## Prerequisites
- .NET 10 SDK
- SQL Server LocalDB (for development) or Azure SQL
- Azure Storage Account (for receipt blobs)
- Microsoft Entra ID app registration (for auth)
- Dynamics 365 Finance tenant (optional for dev; D365 failures save as `D365SyncPending`)

## Quickstart

```bash
git clone <repo>
cd <repo>

# Restore
dotnet restore ExpenseApp.slnx

# Apply DB migrations (requires LocalDB)
dotnet ef database update --project src/ExpenseApp.Infrastructure --startup-project src/ExpenseApp.Web

# Run
dotnet run --project src/ExpenseApp.Web
```

## User Secrets (Development)
```bash
cd src/ExpenseApp.Web
dotnet user-secrets set "AzureAd:TenantId" "<your-tenant-id>"
dotnet user-secrets set "AzureAd:ClientId" "<your-client-id>"
dotnet user-secrets set "AzureAd:ClientSecret" "<your-client-secret>"
dotnet user-secrets set "BlobStorage:ConnectionString" "<your-connection-string>"
dotnet user-secrets set "D365:BaseUrl" "https://<d365-host>"
```

## Entra ID App Registration
1. Register an app in Azure Entra ID (https://portal.azure.com/#view/Microsoft_AAD_RegisteredApps)
2. Add a Redirect URI: `https://localhost:7xxx/signin-oidc`
3. Add app roles: `Expense.Approve` and `Expense.Admin`
4. Grant required API permissions
5. Copy `TenantId` and `ClientId` into user secrets

## Solution Structure
```
ExpenseApp.slnx
├── src/
│   ├── ExpenseApp.Domain/          # Entities, enums
│   ├── ExpenseApp.Application/     # Interfaces, DTOs, services
│   ├── ExpenseApp.Infrastructure/  # EF Core, D365 client, Blob, background sync
│   └── ExpenseApp.Web/             # ASP.NET Core host, Razor Pages, API controllers
└── tests/
    ├── ExpenseApp.UnitTests/        # Service unit tests (NSubstitute, FluentAssertions)
    └── ExpenseApp.IntegrationTests/ # Repository integration tests (SQLite in-memory)
```

## Running Tests
```bash
dotnet test ExpenseApp.slnx
```
