# Research: 001-expenses-landing-form

**Phase**: 0 — Pre-Design Research  
**Branch**: `001-expenses-landing-form`  
**Date**: 2026-04-10

---

## 1. D365 Finance OData — Expense Creation

**Decision**: Use the `ExpenseReportLines` OData entity for creating expense records.

**Rationale**: `ExpenseReportLines` is the standard OData-exposed entity in D365 Finance for expense line creation. `ExpenseJournalLines` is used for posted journal entries, not the mobile/web expense entry workflow.

**Base URL pattern**:
```
POST https://{environment}.dynamics.com/data/ExpenseReportLines
Authorization: Bearer {access_token}
Content-Type: application/json
```

**Minimum required fields**:
| Field | Type | Note |
|-------|------|------|
| `ExpenseReportNumber` | string | Header report ID; generate if creating new report |
| `LineNum` | decimal | Line number within the report |
| `Amount` | decimal | Expense amount |
| `CurrencyCode` | string | ISO 4217 (e.g., `USD`) |
| `TransactionDate` | string | ISO 8601 date |
| `Description` | string | Expense description |
| `ExpenseCategoryName` | string | Maps to D365 expense category |

**Idempotency**: D365 OData does not have a native idempotency key. Store the client-generated `IdempotencyKey` (GUID) in the local `Expense` record. Before any POST to D365, query local DB for `D365RecordId` by `IdempotencyKey`. If present, skip creation and return the existing ID.

**Authentication**: OAuth 2.0 client-credentials flow targeting `https://{environment}.dynamics.com/.default` scope. Token acquired via `Microsoft.Identity.Client` (MSAL).

**Alternatives considered**: Using the D365 batch API for atomic header + line creation. Rejected for initial scope — single-line expenses are sufficient and reduce D365 integration complexity.

---

## 2. HTTP Retry with Exponential Back-off

**Decision**: Use `Microsoft.Extensions.Http.Resilience` (`AddStandardResilienceHandler`).

**Rationale**: This is a Microsoft-published NuGet package that wraps Polly with Microsoft-recommended defaults. It satisfies the strictly Microsoft stack requirement and is the preferred pattern in .NET 8 for typed HTTP client resilience.

**Configuration** (`Program.cs`):
```csharp
builder.Services.AddHttpClient<ID365ExpenseClient, D365ExpenseClient>(client =>
{
    client.BaseAddress = new Uri(configuration["D365:BaseUrl"]!);
})
.AddStandardResilienceHandler(options =>
{
    options.Retry.MaxRetryAttempts = 5;
    options.Retry.BackoffType = DelayBackoffType.Exponential;
    options.Retry.UseJitter = true;
    options.Retry.BaseDelay = TimeSpan.FromSeconds(30);
    options.TotalRequestTimeout.Timeout = TimeSpan.FromHours(1);
});
```

**Background retry for `D365_SYNC_PENDING`**: Use `BackgroundService` (`ExecuteAsync` with `PeriodicTimer`) polling the database every 5 minutes. Create a new DI scope per iteration to safely resolve `AppDbContext` (scoped) from the singleton-lifetime hosted service.

**Retry exhaustion threshold**: Configurable via `appsettings.json` (`D365:MaxRetryAttempts`, default `5`). After exhaustion, set `SyncStatus = D365_SYNC_FAILED` and raise Azure Monitor alert via `TelemetryClient.TrackEvent`.

**Alternatives considered**: Azure Service Bus for durable retry queue. Deferred — adds infrastructure complexity and a message broker dependency. The `BackgroundService` approach is sufficient at the expected expense submission volume.

---

## 3. Append-Only Audit Log (EF Core)

**Decision**: Model `ApprovalLog` as a standard EF Core entity with a primary key, enforced append-only at the application layer. Add a database migration that removes `UPDATE` and `DELETE` table privileges from the application DB login.

**Rationale**: EF Core has no built-in append-only enforcement. `HasNoKey()` is for keyless entities (views/raw queries) and is not appropriate for an insertable table. The correct pattern is: model normally, never call `Entry(entity).State = Modified` or `DbContext.Remove`, and enforce at the DB permission level.

**Implementation pattern**:
```csharp
// ApprovalLog entity — immutable after insert
public sealed class ApprovalLog
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid ExpenseId { get; init; }
    public string ApproverIdentity { get; init; } = string.Empty; // Entra ID OID
    public string ApproverRole { get; init; } = string.Empty;
    public ApprovalAction Action { get; init; }
    public string? RejectionReason { get; init; }
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
    public ApprovalOutcome Outcome { get; init; }
}
```

All properties are `init`-only — mutation after construction is impossible. The repository exposes only `AddAsync` / `GetByExpenseIdAsync` — no update or delete methods exist.

**DB-level enforcement** (migration SQL):
```sql
REVOKE UPDATE ON [dbo].[ApprovalLogs] FROM [app_user];
REVOKE DELETE ON [dbo].[ApprovalLogs] FROM [app_user];
```

**Alternatives considered**: Separate Azure Storage Table or Azure Monitor Log Analytics as the append-only sink. Deferred — keeping it in Azure SQL simplifies the data model and avoids the need for a second data store in the initial version.

---

## 4. Receipt Storage & SAS URL Generation

**Decision**: Store receipts in Azure Blob Storage (private container). Generate 15-minute read-only SAS URIs server-side for approver receipt viewing.

**Rationale**: Azure Blob Storage satisfies the Microsoft-stack mandate. Private container access prevents unauthenticated direct access. Server-side SAS generation keeps the storage account key out of the browser.

**Upload pattern** (back-end API):
```csharp
var blobName = $"receipts/{expenseId}/{Guid.NewGuid()}{extension}";
var blobClient = _containerClient.GetBlobClient(blobName);
await blobClient.UploadAsync(stream, new BlobUploadOptions
{
    HttpHeaders = new BlobHttpHeaders { ContentType = contentType }
});
return blobName; // stored as ReceiptStorageKey
```

**SAS URL generation** (for approver view):
```csharp
var blobClient = _containerClient.GetBlobClient(receiptStorageKey);
var sasBuilder = new BlobSasBuilder
{
    BlobContainerName = _containerClient.Name,
    BlobName = receiptStorageKey,
    Resource = "b",
    ExpiresOn = DateTimeOffset.UtcNow.AddMinutes(15)
};
sasBuilder.SetPermissions(BlobSasPermissions.Read);
return blobClient.GenerateSasUri(sasBuilder);
```

**Managed identity**: In production, use `DefaultAzureCredential` + `UserDelegationSasBuilder` to generate SAS without storing storage account keys. Connection string with `StorageSharedKeyCredential` is acceptable for local development only (via .NET User Secrets).

**Alternatives considered**: Storing receipts as VARBINARY in Azure SQL. Rejected — binary column storage in SQL inflates DB cost and backup size; Blob Storage is the correct tool for binary large objects.

---

## 5. Microsoft Entra ID App Roles

**Decision**: Define three app roles in the Entra ID app registration: `Expense.Submit` (default for all authenticated users), `Expense.Approve`, `Expense.Admin`. Use ASP.NET Core policy-based authorisation consuming the `roles` claim.

**Rationale**: App roles are the recommended pattern for Entra ID RBAC when roles are application-defined rather than directory-group defined. They appear in both ID tokens (web UI) and access tokens (API calls).

**Policy configuration** (`Program.cs`):
```csharp
builder.Services
    .AddMicrosoftIdentityWebAppAuthentication(builder.Configuration, "AzureAd");

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("ApproverPolicy", policy =>
        policy.RequireRole("Expense.Approve"));
    options.AddPolicy("AdminPolicy", policy =>
        policy.RequireRole("Expense.Admin"));
    // All authenticated users can submit; no extra policy needed beyond [Authorize]
});
```

**Controller usage**:
```csharp
[Authorize]
public class ExpensesController : Controller { /* ... */ }

[Authorize(Policy = "ApproverPolicy")]
public class ApprovalsController : Controller { /* ... */ }

[Authorize(Policy = "AdminPolicy")]
public class AdminSyncController : Controller { /* ... */ }
```

**App role claim extraction** (for audit log):
```csharp
// Entra ID returns roles as individual claims — not a single comma-separated value
var roles = User.FindAll("roles").Select(c => c.Value).ToList();
var primaryRole = roles.FirstOrDefault() ?? "Unknown";
var userOid = User.FindFirstValue("oid") ?? throw new InvalidOperationException("OID claim missing");
```

**Alternatives considered**: Azure AD Groups mapped to roles. Groups bloat the token when users are in many groups (token overage). App roles are scoped to the application and avoid token overage issues.

---

## 6. Unit Testing Strategy

**Decision**: xUnit + NSubstitute (mocking) + FluentAssertions (assertions). All pre-approved by the project constitution.

**Test project**: `ExpenseApp.UnitTests` — tests application services in isolation with mocked infrastructure dependencies.

**Key test areas**:
| Area | What to test |
|------|-------------|
| `ExpenseService.CreateExpenseAsync` | Validation, save to DB, D365 dispatch, pending on D365 failure |
| `ApprovalService.ApproveAsync` | Status transition, audit log write, 403 on wrong role |
| `ApprovalService.RejectAsync` | Status transition, rejection reason persisted, audit log |
| `D365SyncService.SyncAsync` | Idempotency key check, correct fields sent, sync status update |
| `ReceiptValidator` | File type rejection, file size rejection, threshold logic |
| `BackgroundSyncService` | Polls pending, calls sync, transitions to FAILED after max retries |
| `AdminSyncService.RetrySyncAsync` | Resets FAILED → calls D365 → audit logs outcome |

**Pattern**: Arrange/Act/Assert with NSubstitute for all I/O interfaces (`IExpenseRepository`, `ID365ExpenseClient`, `IReceiptStorageService`, `IAuditLogRepository`).

```csharp
[Fact]
public async Task CreateExpenseAsync_WhenD365Fails_SetsStatusToPending()
{
    // Arrange
    var repo = Substitute.For<IExpenseRepository>();
    var d365Client = Substitute.For<ID365ExpenseClient>();
    d365Client.CreateExpenseAsync(Arg.Any<D365ExpenseRequest>(), Arg.Any<CancellationToken>())
              .ThrowsAsync(new HttpRequestException("D365 unavailable"));
    var sut = new ExpenseService(repo, d365Client, ...);

    // Act
    var result = await sut.CreateExpenseAsync(validRequest, CancellationToken.None);

    // Assert
    result.SyncStatus.Should().Be(ExpenseSyncStatus.D365SyncPending);
    await repo.Received(1).SaveAsync(Arg.Is<Expense>(e =>
        e.SyncStatus == ExpenseSyncStatus.D365SyncPending));
}
```
