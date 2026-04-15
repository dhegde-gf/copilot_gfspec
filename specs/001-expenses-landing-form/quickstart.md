# Quickstart: Expenses Landing Form

**Feature**: 001-expenses-landing-form  
**Stack**: C# / .NET 8, ASP.NET Core, Azure SQL, Microsoft Entra ID, Azure Blob Storage

---

## Prerequisites

| Tool | Version | Install |
|------|---------|---------|
| .NET SDK | 8.x LTS | https://dotnet.microsoft.com/download/dotnet/8.0 |
| Visual Studio 2022 / VS Code | Latest | https://visualstudio.microsoft.com |
| Azure CLI | Latest | `winget install Microsoft.AzureCLI` |
| SQL Server (local) | 2022 or LocalDB | Included with Visual Studio |
| Azure subscription | — | Required for Blob Storage, Key Vault, Entra ID |

---

## Step 1 — Clone and Restore

```powershell
git clone <repo-url>
cd copilot_gfspec
dotnet restore
```

---

## Step 2 — Configure Local Secrets

Never commit secrets. Use .NET User Secrets for local development.

```powershell
# From the ExpenseApp.Web project directory
cd src/ExpenseApp.Web
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\MSSQLLocalDB;Database=ExpenseAppDev;Trusted_Connection=True;"
dotnet user-secrets set "AzureAd:TenantId"     "<your-entra-tenant-id>"
dotnet user-secrets set "AzureAd:ClientId"     "<your-app-registration-client-id>"
dotnet user-secrets set "AzureAd:ClientSecret" "<your-app-registration-client-secret>"
dotnet user-secrets set "D365:BaseUrl"         "https://<your-d365-environment>.dynamics.com"
dotnet user-secrets set "D365:TenantId"        "<d365-tenant-id>"
dotnet user-secrets set "D365:ClientId"        "<d365-service-principal-client-id>"
dotnet user-secrets set "D365:ClientSecret"    "<d365-service-principal-client-secret>"
dotnet user-secrets set "BlobStorage:ConnectionString" "<azure-storage-connection-string>"
dotnet user-secrets set "BlobStorage:ContainerName"    "receipts"
```

> **Production**: All secrets are stored in Azure Key Vault. The app reads them via `DefaultAzureCredential`. No secrets appear in `appsettings.json`.

---

## Step 3 — Apply Database Migrations

```powershell
cd src/ExpenseApp.Web
dotnet ef database update --project ../ExpenseApp.Infrastructure
```

This creates the Azure SQL / LocalDB schema and seeds:
- `ExpenseTypeConfigs` from `appsettings.json` → `ExpenseTypes` array
- `CurrencyConfigs` from `appsettings.json` → `Currencies` array

To add a new migration after model changes:
```powershell
dotnet ef migrations add <MigrationName> --project ../ExpenseApp.Infrastructure --startup-project .
```

---

## Step 4 — Configure Expense Types and Currencies

Edit `src/ExpenseApp.Web/appsettings.json` (or Azure App Configuration in deployed environments):

```json
{
  "ExpenseTypes": [
    { "Code": "TRAVEL",        "DisplayName": "Travel",                 "D365CategoryCode": "Travel" },
    { "Code": "MEALS",         "DisplayName": "Meals & Entertainment",  "D365CategoryCode": "Meals" },
    { "Code": "ACCOMMODATION", "DisplayName": "Accommodation",          "D365CategoryCode": "Hotel" },
    { "Code": "EQUIPMENT",     "DisplayName": "Equipment",              "D365CategoryCode": "Equipment" },
    { "Code": "OTHER",         "DisplayName": "Other",                  "D365CategoryCode": "Other" }
  ],
  "Currencies": [
    { "Code": "USD", "DisplayName": "US Dollar" },
    { "Code": "GBP", "DisplayName": "British Pound" },
    { "Code": "EUR", "DisplayName": "Euro" },
    { "Code": "AUD", "DisplayName": "Australian Dollar" }
  ],
  "ReceiptThreshold": 25.00,
  "D365Sync": {
    "MaxRetryAttempts": 5,
    "BackgroundPollingIntervalMinutes": 5
  }
}
```

---

## Step 5 — Register the Entra ID App

1. In the [Azure Portal](https://portal.azure.com), go to **Entra ID → App registrations → New registration**.
2. Set redirect URI: `https://localhost:5001/signin-oidc` (or your dev port).
3. Under **App roles**, create:
   - `Expense.Approve` — Allowed member types: Users/Groups
   - `Expense.Admin` — Allowed member types: Users/Groups
4. Assign users/groups to roles under **Enterprise applications → {your app} → Users and groups**.
5. Copy the **Tenant ID** and **Client ID** into user secrets (Step 2).

---

## Step 6 — Build and Run

```powershell
cd src/ExpenseApp.Web
dotnet build
dotnet run
```

Navigate to `https://localhost:5001`. You will be redirected to Entra ID sign-in.

---

## Step 7 — Run Tests

```powershell
# From repo root
dotnet test

# With coverage report
dotnet test --collect:"XPlat Code Coverage"
reportgenerator -reports:"**/coverage.cobertura.xml" -targetdir:"coverage-report" -reporttypes:Html
```

Unit tests are in `tests/ExpenseApp.UnitTests/`.  
Integration tests (EF Core + SQLite in-memory) are in `tests/ExpenseApp.IntegrationTests/`.

---

## Step 8 — Verify API Documentation

With the app running, open the Swagger UI:

```
https://localhost:5001/swagger
```

The generated OpenAPI spec is also available at:

```
https://localhost:5001/swagger/v1/swagger.json
```

Commit this file if it changes: `src/ExpenseApp.Web/wwwroot/swagger/v1/swagger.json`

---

## Common Commands

| Goal | Command |
|------|---------|
| Run app | `dotnet run --project src/ExpenseApp.Web` |
| Hot reload | `dotnet watch --project src/ExpenseApp.Web` |
| Run all tests | `dotnet test` |
| Format check | `dotnet format --verify-no-changes` |
| Auto-format | `dotnet format` |
| Add migration | `dotnet ef migrations add <Name> --project src/ExpenseApp.Infrastructure --startup-project src/ExpenseApp.Web` |
| Update database | `dotnet ef database update --project src/ExpenseApp.Infrastructure --startup-project src/ExpenseApp.Web` |
| List NuGet packages | `dotnet list package --include-transitive` |

---

## Troubleshooting

**"Unable to connect to D365"**: Verify `D365:BaseUrl`, `D365:ClientId`, and `D365:ClientSecret` in user secrets. Ensure the service principal has the `Finance and Operations` API permission in Entra ID.

**"No receipts container found"**: Ensure the Blob Storage container name in user secrets matches an existing container. Create it in the Azure Portal or with `az storage container create --name receipts --account-name <your-account>`.

**"Access Denied" on /approvals**: The signed-in user does not have the `Expense.Approve` app role assigned. Assign via Entra ID → Enterprise applications → Users and groups.

**EF migrations fail**: Confirm `ConnectionStrings:DefaultConnection` is set correctly in user secrets. For LocalDB, ensure SQL Server LocalDB is installed (`sqllocaldb info`).
