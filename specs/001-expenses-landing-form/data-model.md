# Data Model: 001-expenses-landing-form

**Phase**: 1 — Design  
**Branch**: `001-expenses-landing-form`  
**Date**: 2026-04-10

---

## Entity Overview

```
Expense ──────────────── ApprovalLog   (1 to many, append-only)
   │
   └── ExpenseTypeConfig  (many-to-one via ExpenseType code)
   └── CurrencyConfig     (many-to-one via CurrencyCode)
```

---

## Entities

### Expense

Primary data record. Persisted in Azure SQL Database via EF Core.

| Property | Type | Constraints | Notes |
|----------|------|-------------|-------|
| `Id` | `Guid` | PK, non-nullable | System-generated (`Guid.NewGuid()`) |
| `EmployeeNumber` | `string` | Required, max 20, alphanumeric only | Pre-populated from Entra ID claim or manually entered |
| `ExpenseType` | `string` | Required, FK → `ExpenseTypeConfig.Code` | Maps to D365 expense category |
| `Amount` | `decimal(18,2)` | Required, > 0, ≤ 9,999,999.99 | Max 2 decimal places |
| `CurrencyCode` | `string(3)` | Required, FK → `CurrencyConfig.Code` | ISO 4217 |
| `Date` | `DateOnly` | Required | Calendar date of the expense |
| `Description` | `string?` | Optional, max 150 characters | Free-text description |
| `ReceiptStorageKey` | `string?` | Required when Amount > receipt threshold | Azure Blob Storage path key |
| `SyncStatus` | `ExpenseSyncStatus` | Required, default `NotSynced` | D365 sync lifecycle enum |
| `D365RecordId` | `string?` | Nullable | Set on successful D365 sync |
| `IdempotencyKey` | `Guid` | Required, unique index | Client-generated; prevents duplicate D365 records |
| `ApprovalStatus` | `ExpenseApprovalStatus` | Required, default `PendingApproval` | Approval workflow enum |
| `CreatedByUserOid` | `string` | Required | Entra ID Object ID (OID) of submitting user |
| `CreatedAt` | `DateTimeOffset` | Required, set on insert | UTC timestamp |
| `UpdatedAt` | `DateTimeOffset` | Required, updated on each change | UTC timestamp |
| `FailureReason` | `string?` | Optional, max 500 | Set when `SyncStatus = D365SyncFailed`; describes the last D365 error response |
| `LastD365AttemptAt` | `DateTimeOffset?` | Optional | UTC timestamp of the most recent D365 sync attempt (success or failure) |

**State Transitions — `SyncStatus`**:
```
NotSynced → D365SyncPending (on D365 call failure during submission)
         → D365Synced       (on successful D365 creation)
D365SyncPending → D365Synced (on successful background retry)
               → D365SyncFailed (on retry exhaustion)
D365SyncFailed → D365Synced (on successful admin-triggered manual re-sync)
```

**State Transitions — `ApprovalStatus`**:
```
PendingApproval → Approved (by Approver role action)
               → Rejected  (by Approver role action)
```

**Validation rules**:
- `EmployeeNumber`: `^[a-zA-Z0-9]{1,20}$`
- `Amount`: `> 0` and `<= 9999999.99` and exactly ≤ 2 decimal places
- `ReceiptStorageKey`: required when `Amount > ReceiptThresholdConfig`
- `Description`: max 150 characters when provided

---

### ApprovalLog

Immutable audit record. Append-only — no UPDATE or DELETE at application or DB level.

| Property | Type | Constraints | Notes |
|----------|------|-------------|-------|
| `Id` | `Guid` | PK, non-nullable | System-generated |
| `ExpenseId` | `Guid` | Required, FK → `Expense.Id` | The expense being acted on |
| `ApproverIdentity` | `string` | Required | Entra ID OID of the acting user — NOT a display name or email |
| `ApproverRole` | `string` | Required | The Entra ID app role the actor held at action time |
| `Action` | `ApprovalAction` | Required | `Approved`, `Rejected`, or `Denied` |
| `RejectionReason` | `string?` | Optional, max 500 characters | Present only for `Rejected` action |
| `Timestamp` | `DateTimeOffset` | Required | UTC timestamp set at insert time |
| `Outcome` | `ApprovalOutcome` | Required | `Success` or `Denied` |

**Enforcement of append-only**:
- All properties are `init`-only in the C# record — mutation after construction is impossible.
- The `IApprovalLogRepository` interface exposes only `AddAsync` and `GetByExpenseIdAsync` — no update or delete operations.
- A database migration revokes `UPDATE` and `DELETE` on `ApprovalLogs` from the application DB login.

**Contains no sensitive field values**: `ApproverIdentity` is the Entra ID OID (a GUID), not an email or display name.

---

### ExpenseTypeConfig

Configuration entity. Seeded from `appsettings.json` / Azure App Configuration. Not user-editable via the UI.

| Property | Type | Constraints | Notes |
|----------|------|-------------|-------|
| `Code` | `string` | PK, required | Unique short code (e.g., `TRAVEL`) |
| `DisplayName` | `string` | Required, max 100 | Shown in the expense type dropdown |
| `D365CategoryCode` | `string` | Required | Exact category code sent to D365 OData |
| `IsActive` | `bool` | Required, default `true` | Inactive types hidden from dropdown |

---

### CurrencyConfig

Configuration entity. Seeded from `appsettings.json` / Azure App Configuration.

| Property | Type | Constraints | Notes |
|----------|------|-------------|-------|
| `Code` | `string(3)` | PK, ISO 4217 | e.g., `USD`, `GBP`, `EUR`, `AUD` |
| `DisplayName` | `string` | Required, max 50 | e.g., `US Dollar` |
| `IsActive` | `bool` | Required, default `true` | Inactive currencies hidden from dropdown |

---

## Enums

### `ExpenseSyncStatus`
```csharp
public enum ExpenseSyncStatus
{
    NotSynced,        // Initial state; D365 call not yet attempted
    D365SyncPending,  // D365 call failed; pending background retry
    D365Synced,       // Successfully created in D365
    D365SyncFailed    // All retries exhausted; requires admin intervention
}
```

### `ExpenseApprovalStatus`
```csharp
public enum ExpenseApprovalStatus
{
    PendingApproval,  // Awaiting approver action
    Approved,         // Approved by an authorised approver
    Rejected          // Rejected by an authorised approver
}
```

### `ApprovalAction`
```csharp
public enum ApprovalAction
{
    Approved,          // Approver approved the expense
    Rejected,          // Approver rejected the expense
    Denied,            // Unauthorised user attempted to approve/reject; action denied
    AdminSyncRetried   // Admin triggered a manual D365 re-sync; recorded regardless of outcome
}
```

### `ApprovalOutcome`
```csharp
public enum ApprovalOutcome
{
    Success,  // The intended action completed successfully
    Denied    // The action was denied (unauthorised attempt)
}
```

---

## EF Core Configuration Notes

- `Expense.IdempotencyKey`: unique index (`HasIndex(e => e.IdempotencyKey).IsUnique()`)
- `ApprovalLog`: no `DbSet<ApprovalLog>` update/delete methods exposed; migration disables table-level UPDATE/DELETE for the app login
- `ExpenseTypeConfig` and `CurrencyConfig`: seeded via `HasData()` in migrations, refreshed on deployment from app configuration
- Nullable reference types enabled across all entity files
- All entities use `init`-only setters where mutation after construction is not required
- `DateOnly` maps to `date` column type in SQL Server via `.HasColumnType("date")`
- `DateTimeOffset` columns use UTC; `DateTimeOffset.UtcNow` used at all insert points

---

## Azure SQL Schema Overview

```
dbo.Expenses
    Id                 uniqueidentifier  NOT NULL  PK
    EmployeeNumber     nvarchar(20)      NOT NULL
    ExpenseType        nvarchar(50)      NOT NULL  FK → ExpenseTypeConfigs.Code
    Amount             decimal(18,2)     NOT NULL
    CurrencyCode       nchar(3)          NOT NULL  FK → CurrencyConfigs.Code
    Date               date              NOT NULL
    Description        nvarchar(150)     NULL
    ReceiptStorageKey  nvarchar(500)     NULL
    SyncStatus         int               NOT NULL  DEFAULT 0
    D365RecordId       nvarchar(100)     NULL
    IdempotencyKey     uniqueidentifier  NOT NULL  UNIQUE
    ApprovalStatus     int               NOT NULL  DEFAULT 0
    CreatedByUserOid   nvarchar(36)      NOT NULL
    CreatedAt          datetimeoffset    NOT NULL
    UpdatedAt          datetimeoffset    NOT NULL
    FailureReason      nvarchar(500)     NULL
    LastD365AttemptAt  datetimeoffset    NULL

dbo.ApprovalLogs
    Id                 uniqueidentifier  NOT NULL  PK
    ExpenseId          uniqueidentifier  NOT NULL  FK → Expenses.Id
    ApproverIdentity   nvarchar(36)      NOT NULL
    ApproverRole       nvarchar(100)     NOT NULL
    Action             int               NOT NULL
    RejectionReason    nvarchar(500)     NULL
    Timestamp          datetimeoffset    NOT NULL
    Outcome            int               NOT NULL

dbo.ExpenseTypeConfigs
    Code               nvarchar(50)      NOT NULL  PK
    DisplayName        nvarchar(100)     NOT NULL
    D365CategoryCode   nvarchar(100)     NOT NULL
    IsActive           bit               NOT NULL  DEFAULT 1

dbo.CurrencyConfigs
    Code               nchar(3)          NOT NULL  PK
    DisplayName        nvarchar(50)      NOT NULL
    IsActive           bit               NOT NULL  DEFAULT 1
```
