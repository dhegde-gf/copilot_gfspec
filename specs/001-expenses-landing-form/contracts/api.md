# API Contract: Expense Management

**Feature**: 001-expenses-landing-form  
**Base URL**: `/api`  
**Auth**: All endpoints require a valid Microsoft Entra ID bearer token (`Authorization: Bearer {token}`).  
**Content-Type**: `application/json` unless noted.  
**Error format**: RFC 7807 Problem Details (`application/problem+json`).

---

## Roles

| Role | Entra ID App Role Value | Permitted endpoints |
|------|------------------------|---------------------|
| Authenticated user | *(any authenticated)* | `POST /expenses`, `GET /expenses` |
| Approver | `Expense.Approve` | `GET /approvals`, `POST /approvals/{id}/approve`, `POST /approvals/{id}/reject` |
| Admin | `Expense.Admin` | `GET /admin/sync/failed`, `POST /admin/sync/{id}/retry` |

---

## Endpoints

### POST /api/expenses

Create a new expense. Saves to Azure SQL, submits to D365, uploads receipt.

**Authorization**: Any authenticated user.

**Request**: `multipart/form-data`

| Field | Type | Required | Constraints |
|-------|------|----------|-------------|
| `expenseType` | string | Yes | Must match an active `ExpenseTypeConfig.Code` |
| `amount` | number | Yes | > 0, ≤ 9999999.99, ≤ 2 decimal places |
| `currencyCode` | string | Yes | Must match an active `CurrencyConfig.Code` (ISO 4217) |
| `date` | string (ISO 8601 date) | Yes | e.g., `2026-04-10` |
| `description` | string | No | Max 150 characters |
| `receipt` | file | Conditional | Required when `amount > ReceiptThreshold`. JPEG/PNG/PDF only, ≤ 5 MB |
| `idempotencyKey` | string (UUID) | Yes | Client-generated GUID; prevents duplicate submissions |

> `employeeNumber` is derived from the authenticated user's Entra ID `employeeId` claim and is not accepted in the request body.

**Responses**:

`201 Created`
```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "employeeNumber": "EMP001",
  "expenseType": "TRAVEL",
  "amount": 150.00,
  "currencyCode": "USD",
  "date": "2026-04-10",
  "description": "Flight to Sydney",
  "syncStatus": "D365Synced",
  "d365RecordId": "EXP-000123",
  "approvalStatus": "PendingApproval",
  "createdAt": "2026-04-10T09:30:00Z"
}
```

`202 Accepted` — D365 sync failed; expense saved locally with `syncStatus: D365SyncPending`
```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "syncStatus": "D365SyncPending",
  "message": "Expense saved. D365 sync is pending due to a temporary error and will be retried automatically."
}
```

`400 Bad Request` — validation failure
```json
{
  "type": "https://tools.ietf.org/html/rfc7807",
  "title": "Validation Failed",
  "status": 400,
  "errors": {
    "amount": ["Amount must not exceed 9,999,999.99."],
    "receipt": ["Receipt is required for expenses over 25.00."]
  }
}
```

`401 Unauthorized` — missing or invalid bearer token  
`409 Conflict` — `idempotencyKey` already exists; returns the existing expense record

---

### GET /api/expenses

List all expenses submitted by the authenticated user, sorted newest-first.

**Authorization**: Any authenticated user (results scoped to the caller's `CreatedByUserOid`).

**Query parameters**:

| Parameter | Type | Default | Description |
|-----------|------|---------|-------------|
| `page` | integer | 1 | 1-based page number |
| `pageSize` | integer | 20 | Max 100 |
| `status` | string | *(all)* | Filter by `approvalStatus`: `PendingApproval`, `Approved`, `Rejected` |

**Response** `200 OK`:
```json
{
  "items": [
    {
      "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "expenseType": "TRAVEL",
      "amount": 150.00,
      "currencyCode": "USD",
      "date": "2026-04-10",
      "description": "Flight to Sydney",
      "syncStatus": "D365Synced",
      "approvalStatus": "PendingApproval",
      "createdAt": "2026-04-10T09:30:00Z"
    }
  ],
  "totalCount": 42,
  "page": 1,
  "pageSize": 20
}
```

`401 Unauthorized`

---

### GET /api/approvals

List all expenses with `approvalStatus = PendingApproval`, across all users.

**Authorization**: `Expense.Approve` role required.

**Query parameters**: `page`, `pageSize` (same as above).

**Response** `200 OK`:
```json
{
  "items": [
    {
      "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "employeeNumber": "EMP001",
      "expenseType": "TRAVEL",
      "amount": 150.00,
      "currencyCode": "USD",
      "date": "2026-04-10",
      "description": "Flight to Sydney",
      "receiptUrl": "https://storage.blob.core.windows.net/receipts/...?sv=...&se=...&sig=...",
      "createdAt": "2026-04-10T09:30:00Z"
    }
  ],
  "totalCount": 5,
  "page": 1,
  "pageSize": 20
}
```

> `receiptUrl` is a 15-minute SAS URI. Absent if no receipt was attached.

`401 Unauthorized` | `403 Forbidden` — caller does not hold `Expense.Approve`

---

### POST /api/approvals/{id}/approve

Approve a pending expense.

**Authorization**: `Expense.Approve` role required.

**Path parameter**: `id` — UUID of the expense.

**Request body**: *(empty)*

**Responses**:

`200 OK`
```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "approvalStatus": "Approved",
  "auditLogId": "a1b2c3d4-..."
}
```

`400 Bad Request` — expense is not in `PendingApproval` status  
`401 Unauthorized` | `403 Forbidden` | `404 Not Found`

---

### POST /api/approvals/{id}/reject

Reject a pending expense with an optional reason.

**Authorization**: `Expense.Approve` role required.

**Path parameter**: `id` — UUID of the expense.

**Request body**:
```json
{
  "reason": "Receipt is illegible. Please resubmit with a clearer image."
}
```

| Field | Type | Required | Constraints |
|-------|------|----------|-------------|
| `reason` | string | No | Max 500 characters |

**Responses**:

`200 OK`
```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "approvalStatus": "Rejected",
  "auditLogId": "a1b2c3d4-..."
}
```

`400 Bad Request` — expense is not in `PendingApproval` status  
`401 Unauthorized` | `403 Forbidden` | `404 Not Found`

---

### GET /api/admin/sync/failed

List all expenses with `syncStatus = D365SyncFailed`.

**Authorization**: `Expense.Admin` role required.

**Query parameters**: `page`, `pageSize`.

**Response** `200 OK`:
```json
{
  "items": [
    {
      "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "employeeNumber": "EMP001",
      "amount": 150.00,
      "currencyCode": "USD",
      "date": "2026-04-10",
      "syncStatus": "D365SyncFailed",
      "lastFailureReason": "D365 returned 503 Service Unavailable",
      "lastFailedAt": "2026-04-10T12:00:00Z"
    }
  ],
  "totalCount": 2,
  "page": 1,
  "pageSize": 20
}
```

`401 Unauthorized` | `403 Forbidden`

---

### POST /api/admin/sync/{id}/retry

Trigger a manual D365 re-sync for a `D365SyncFailed` expense.

**Authorization**: `Expense.Admin` role required.

**Path parameter**: `id` — UUID of the expense.

**Request body**: *(empty)*

**Responses**:

`200 OK` — sync succeeded
```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "syncStatus": "D365Synced",
  "d365RecordId": "EXP-000124"
}
```

`202 Accepted` — sync dispatched but still pending (async)
```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "syncStatus": "D365SyncPending"
}
```

`400 Bad Request` — expense is not in `D365SyncFailed` status  
`401 Unauthorized` | `403 Forbidden` | `404 Not Found`

---

## Reference Endpoints (Read-Only Config)

### GET /api/config/expense-types

Returns the active expense type list for populating the form dropdown.

**Authorization**: Any authenticated user.

**Response** `200 OK`:
```json
[
  { "code": "TRAVEL", "displayName": "Travel" },
  { "code": "MEALS", "displayName": "Meals & Entertainment" },
  { "code": "ACCOMMODATION", "displayName": "Accommodation" },
  { "code": "EQUIPMENT", "displayName": "Equipment" },
  { "code": "OTHER", "displayName": "Other" }
]
```

---

### GET /api/config/currencies

Returns the active currency list for populating the form dropdown.

**Authorization**: Any authenticated user.

**Response** `200 OK`:
```json
[
  { "code": "USD", "displayName": "US Dollar" },
  { "code": "GBP", "displayName": "British Pound" },
  { "code": "EUR", "displayName": "Euro" },
  { "code": "AUD", "displayName": "Australian Dollar" }
]
```
