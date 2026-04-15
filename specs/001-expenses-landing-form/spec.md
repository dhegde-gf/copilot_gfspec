# Feature Specification: Expenses Landing Page with Entry Form

**Feature Branch**: `001-expenses-landing-form`  
**Created**: 2025-07-15  
**Status**: Draft  
**Input**: User description: "expenses landing page with form to enter expenses"

## Clarifications

### Session 2026-04-09

- Q: What should happen when localStorage is unavailable (e.g., private browsing, quota exceeded)? → A: Show a persistent error banner and disable the Add Expense form.
- Q: What are the amount field validation bounds (decimal precision and maximum value)? → A: Maximum 2 decimal places; maximum value 9,999,999.99 — enforced via `max="9999999.99" step="0.01"` HTML attributes plus a JS guard.
- Q: What is the maximum character length for the expense description field? → A: 150 characters — enforced via `maxlength="150"`; display a live character counter (X/150).
- Q: How should rapid/duplicate form submissions be prevented? → A: Disable the submit button immediately on click; re-enable it only after the form has been reset.
- Q: How should the expense list behave when a large number of entries (e.g., 100+) exist? → A: Render all entries directly in the DOM with no pagination or virtualization (YAGNI; personal tracker scale).

### Session 2026-04-09 (D365 Integration)

- Q: Should expenses created in this form also be created in Dynamics 365 Finance expense module? → A: Yes. On successful form submission, the expense MUST be created as an expense record in the configured D365 Finance expense module via the D365 OData API.
- Q: Does D365 integration require a back-end service? → A: Yes. Direct browser-to-D365 calls are prohibited (CORS, credential exposure). A C#/.NET Core back-end API service MUST act as the intermediary. This supersedes the static-only assumption for this feature.
- Q: What D365 authentication mechanism is used? → A: OAuth 2.0 / Azure AD client-credentials flow. The back-end service holds the client secret in Azure Key Vault; no credentials are exposed to the browser.
- Q: What D365 fields are mandatory when creating an expense record? → A: At minimum: expense category, amount, currency code, transaction date, and description. The expense category MUST be mapped from the form's data or selected by the user.
- Q: How should D365 API failures be handled? → A: The expense is saved locally first; if the D365 call fails, the UI shows an error banner and the record is flagged as `D365_SYNC_PENDING` for retry. No silent failures permitted.

### Session 2026-04-10 (Clarifications)

- Q: Is authentication required for the expense form? → A: Yes. Full authentication is required via Microsoft Entra ID (Azure AD). All users must sign in before accessing the form. The employee number is pre-populated from the authenticated user's Entra ID profile claims and rendered read-only.
- Q: Where are expense records durably persisted server-side? → A: Azure SQL Database via Entity Framework Core. Expenses, sync status, approval log, and D365 record references are all persisted server-side in Azure SQL. Browser localStorage is not a primary store.
- Q: Where does an approver perform the approval action? → A: A dedicated approver view is built within this application, on a separate route restricted to users holding the approver role. Approvers see a list of pending expenses and can approve or reject each one from within the app.
- Q: What is the end state and recovery path when D365 sync retries are exhausted? → A: The expense is marked `D365_SYNC_FAILED`. An Azure Monitor alert is raised. A user with the Admin role can trigger a manual re-sync from within the application. No silent discard; no data loss.
- Q: Is currency fixed at application level or selectable per expense? → A: The user selects a currency per expense from a fixed list of supported ISO 4217 currency codes (e.g., USD, GBP, EUR, AUD). The supported list is configurable without a code change.

### Session 2026-04-10 (Field Requirements)

- Q: What format is the employee number, and should it be pre-populated? → A: Employee number is a required alphanumeric field, max 20 characters. If the user is authenticated, it MUST be pre-populated from their profile and rendered read-only. If not authenticated, it is an editable required field.
- Q: How is expense type defined — free text, a fixed enum, or a configurable list? → A: Expense type is a required dropdown populated from a configurable list (e.g., Travel, Meals, Accommodation, Equipment, Other). The list maps directly to D365 expense categories (FR-015) and MUST be configurable without a code change.
- Q: Is receipt attachment mandatory for all expenses? → A: Receipt is required for any expense with an amount above a configurable threshold (default: 25.00). Below the threshold, receipt is optional. The threshold MUST be configurable without a code change.
- Q: What file types and size limits apply to receipt attachments? → A: Accepted types: JPEG, PNG, PDF only. Maximum file size: 5 MB per receipt. Exactly one receipt attachment per expense.
- Q: Where are receipt files stored? → A: Receipt files MUST be stored in secure server-side storage (e.g., Azure Blob Storage, private access). A storage reference key MUST be saved with the expense record. Receipt files MUST NOT be stored in browser localStorage or transmitted directly to D365.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Enter a New Expense (Priority: P1)

A user visits the expenses landing page and uses the form to record a new expense by providing their employee number, expense type, amount, date, description, and an optional or required receipt attachment. After submitting the form, the new expense appears on the page so the user has confirmation it was recorded.

**Why this priority**: This is the core value of the feature — capturing an expense. Without this, nothing else matters.

**Independent Test**: Can be fully tested by opening the page, filling in the expense form, submitting it, and confirming the expense appears in the expense list on the same page. Delivers the primary user value entirely on its own.

**Acceptance Scenarios**:

1. **Given** the user is on the expenses landing page, **When** they fill in the employee number, expense type, amount, date, description, and receipt (where required) and click "Add Expense", **Then** the new expense appears in the expense list on the page with all entered values.
2. **Given** the expense form is submitted successfully, **When** the user views the expense list, **Then** the new expense is displayed with correct employee number, expense type, formatted amount, date, description, and a receipt indicator.
3. **Given** the user submits the form, **When** the entry is saved, **Then** the form is reset to empty so the user can immediately enter another expense.

---

### User Story 2 - View All Recorded Expenses (Priority: P2)

A user can see all previously entered expenses listed on the landing page, including each expense's description, amount, and date, so they have a clear overview of what has been recorded.

**Why this priority**: Viewing the list of expenses reinforces trust that data has been saved and gives the page its primary value beyond the form itself.

**Independent Test**: Can be tested independently by pre-loading a set of expenses and verifying the list renders all of them correctly on page load.

**Acceptance Scenarios**:

1. **Given** expenses have been previously entered, **When** the user loads the expenses landing page, **Then** all recorded expenses are displayed in the list.
2. **Given** no expenses have been entered, **When** the user loads the page, **Then** a friendly empty-state message is shown (e.g., "No expenses yet. Add your first one above.").
3. **Given** multiple expenses exist, **When** the user views the list, **Then** expenses are displayed in reverse chronological order (most recent first).

---

### User Story 3 - Form Validation Feedback (Priority: P3)

A user who submits the form with missing or invalid data receives clear, inline feedback indicating which fields need attention, so they can correct mistakes without frustration.

**Why this priority**: Validation improves data quality and user experience, but the basic happy-path flow (P1) still works without it.

**Independent Test**: Can be tested independently by submitting the form with empty fields or invalid amounts and verifying error messages appear next to the relevant fields.

**Acceptance Scenarios**:

1. **Given** the user leaves the description field blank and submits the form, **When** the form is validated, **Then** an error message is shown next to the description field.
2. **Given** the user enters a non-numeric or negative value in the amount field and submits, **When** the form is validated, **Then** an error message is shown next to the amount field.
3. **Given** the user leaves the date field blank and submits, **When** the form is validated, **Then** an error message is shown next to the date field.
4. **Given** all fields are valid, **When** the form is submitted, **Then** no error messages are shown and the expense is recorded.

---

### Edge Cases

- **Large amount**: The amount field enforces a maximum value of 9,999,999.99 and exactly 2 decimal places (`max="9999999.99" step="0.01"`). A JS guard rejects values outside this range and shows an inline error.
- **Long description**: The description field enforces a maximum of 150 characters (`maxlength="150"`); a live character counter (X/150) is shown. Input beyond 150 characters is blocked by the browser.
- **Rapid submission**: The submit button is disabled immediately on click and re-enabled only after the form resets, preventing duplicate entries from double-taps or repeated Enter presses.
- **Large list (100+ entries)**: All entries are rendered directly in the DOM — no pagination or virtualization. Given localStorage's ~5 MB cap and personal-tracker usage scale, this is sufficient and avoids added complexity.
- **localStorage unavailable**: A persistent error banner is shown at the top of the page and the Add Expense form is disabled with an explanatory message. The error triggers on both initial unavailability (SecurityError) and quota-exceeded conditions.
- **Invalid employee number format**: If the employee number contains non-alphanumeric characters or exceeds 20 characters, an inline validation error is shown and the form cannot be submitted.
- **Receipt required but missing**: If the entered amount exceeds the configured receipt threshold and no file is attached, an inline error is shown adjacent to the receipt field and the form cannot be submitted.
- **Invalid receipt file type**: If the user selects a file that is not JPEG, PNG, or PDF, an inline error is shown immediately on file selection (before submission) and the file is rejected.
- **Receipt file too large**: If the selected receipt file exceeds 5 MB, an inline error is shown and the file is rejected before upload.
- **Receipt upload failure**: If the server-side receipt upload fails after form submission, the expense is NOT saved and the user is shown a descriptive error. No partial save occurs.

---

### User Story 4 — Audit Log of Expense Approvals (Priority: P2)

As an auditor or manager, I need every expense approval action to be
automatically and immutably recorded with who approved it, when, and which
expense was affected, so that there is an accountable trail that cannot be
silently altered.

**Why this priority**: Approval logging is a compliance requirement. Without
an audit trail, there is no accountability for approval decisions and no
basis for dispute resolution or regulatory review.

**Independent Test**: Can be tested independently by triggering an approval
action and querying the audit log to confirm a record was written with the
correct fields (approver identity, role, expense ID, timestamp, outcome).

**Acceptance Scenarios**:

1. **Given** an expense is submitted for approval, **When** an authorised
   approver approves it, **Then** an audit log entry is immediately written
   containing: approver identity, approver role, expense ID, action
   (`APPROVED`), timestamp (UTC), and outcome (`SUCCESS`).
2. **Given** an authorised approver rejects an expense, **When** the
   rejection is confirmed, **Then** an audit log entry is written with
   action `REJECTED` and the stated rejection reason (if provided), without
   including any sensitive field values.
3. **Given** an unauthorised user attempts to approve an expense, **When**
   the attempt is made, **Then** the action is denied, no approval state
   change occurs, and an audit log entry is written with outcome `DENIED`
   and the attempted user's identity.
4. **Given** any approval audit log entry has been written, **When** the log
   is queried, **Then** the entry is immutable — it MUST NOT be editable or
   deleteable by any application-level operation, including by administrators.

---

### User Story 5 — Create Expense in D365 Finance Expense Module (Priority: P1)

As a user, when I submit an expense through the form, I need it to be
automatically created as an expense record in the Dynamics 365 Finance
expense module, so that the expense is immediately available for approval
workflow in D365 without any manual re-entry.

**Why this priority**: D365 is the system of record for expense management
and finance reporting. An expense that exists only locally has no business
value until it reaches D365. This is P1 because it is the primary
intergration outcome of the feature.

**Independent Test**: Can be tested independently by submitting a valid
expense form and then querying the D365 OData `ExpenseJournalLines` (or
equivalent) entity to confirm a matching record was created with the
correct fields.

**Acceptance Scenarios**:

1. **Given** a user submits a valid expense form, **When** the back-end API
   receives the request, **Then** the back-end MUST call the D365 OData API
   to create an expense record containing: expense category, amount,
   currency code, transaction date, and description, and MUST return the
   D365-assigned expense record ID to the calling client.
2. **Given** the D365 expense record is created successfully, **When** the
   UI receives the response, **Then** the expense is marked as `D365_SYNCED`
   in the local list, and the D365 record ID is displayed or stored
   alongside the local entry.
3. **Given** the D365 API call fails (network error, D365 unavailable, or
   validation rejection), **When** the failure is detected, **Then** the
   expense is saved locally with status `D365_SYNC_PENDING`, a visible error
   banner informs the user, and no silent failure occurs.
4. **Given** an expense is in `D365_SYNC_PENDING` state, **When** the
   back-end retries the D365 API call and it succeeds, **Then** the expense
   status is updated to `D365_SYNCED` and the D365 record ID is recorded.
5. **Given** the back-end attempts to create a duplicate expense in D365
   (same idempotency key), **When** D365 returns a duplicate error, **Then**
   the existing D365 record ID is used and the expense is marked
   `D365_SYNCED` without creating a second record.

---

### User Story 6 — Approver View: Review and Action Pending Expenses (Priority: P2)

As an authorised approver, I need a dedicated view within the application
that lists all expenses pending my approval, so that I can review each
expense's details and approve or reject it without leaving the application
or switching to D365.

**Why this priority**: The approval workflow is a compliance requirement.
Without an in-app approver surface, approvers have no actionable interface
and the audit log (US-4) has no trigger point within the system.

**Independent Test**: Can be tested independently by signing in as a user
with the approver role, navigating to the approver route, and verifying
that pending expenses are listed and that approve/reject actions update
the expense status and produce an audit log entry.

**Acceptance Scenarios**:

1. **Given** a user with the approver role signs in and navigates to the
   approver view, **When** the page loads, **Then** all expenses with status
   `PENDING_APPROVAL` are listed, showing employee number, expense type,
   amount, date, description, and a receipt preview/download link.
2. **Given** the approver is viewing a pending expense, **When** they click
   “Approve”, **Then** the expense status is updated to `APPROVED`, the
   action is removed from the pending list, and an audit log entry is written
   per FR-013.
3. **Given** the approver is viewing a pending expense, **When** they click
   “Reject” and optionally enter a rejection reason, **Then** the expense
   status is updated to `REJECTED`, it is removed from the pending list, and
   an audit log entry is written per FR-013 including the rejection reason.
4. **Given** a user without the approver role attempts to access the approver
   route, **When** the route is requested, **Then** they are redirected to an
   “Access Denied” page and no expense data is returned. An audit log entry
   is written with outcome `DENIED`.
5. **Given** there are no expenses pending approval, **When** the approver
   loads the view, **Then** a clear empty-state message is displayed (e.g.,
   “No expenses awaiting approval.”).: The page MUST display an expense entry form with all of the following fields: employee number (text, required), expense type (dropdown, required), amount (numeric, required), date (date picker, required), description (text, optional, max 150 characters), and receipt (file attachment, conditionally required — see FR-019).
- **FR-002**: The form MUST prevent submission when required fields (description, amount, date) are empty.
- **FR-003**: The form MUST prevent submission when the amount field contains a non-numeric or negative value, a value exceeding 9,999,999.99, or more than 2 decimal places.
- **FR-003a**: The description field MUST enforce a maximum length of 150 characters via `maxlength="150"` and MUST display a live character counter (X/150) adjacent to the field.
- **FR-003b**: The submit button MUST be disabled immediately upon a valid form submission attempt and MUST be re-enabled only after the form has been fully reset.
- **FR-003c**: If the back-end API is unavailable or returns an unrecoverable error on page load, the page MUST display a persistent error banner and MUST disable the expense form with an explanatory inline message.
- **FR-004**: Upon successful form submission, the system MUST add the new expense to the displayed expense list without requiring a page reload.
- **FR-005**: Upon successful submission, the form MUST be cleared/reset so the user can immediately enter another expense.
- **FR-006**: The expense list MUST display each expense's description, amount (formatted as currency), and date.
- **FR-007**: The expense list MUST display expenses in reverse chronological order (newest first).
- **FR-008**: When no expenses exist, the page MUST display an empty-state message.
- **FR-009**: Expense data MUST persist across page reloads so the user does not lose entries when the page is refreshed or reopened in the same browser.
- **FR-010**: The page MUST be fully usable with keyboard navigation only.
- **FR-011**: The page MUST meet WCAG 2.1 Level AA accessibility requirements.
- **FR-012**: The application MUST be implemented as an ASP.NET Core web application (Razor Pages) backed by a back-end API. No standalone static HTML deployment is permitted; a server-side runtime is required to support Entra ID authentication, Azure SQL persistence, and D365 OData integration.
- **FR-013**: Every expense approval action (approve, reject, or denied attempt) MUST generate an audit log entry. The audit log entry MUST capture: approver identity, approver role, expense ID, action type (`APPROVED` / `REJECTED` / `DENIED`), timestamp (UTC), and outcome. Writing the audit log entry MUST be atomic with the approval state change — if the log write fails, the approval MUST NOT be committed.
- **FR-014**: Audit log entries for expense approvals MUST be stored in an append-only, tamper-evident sink separate from the primary expense data store. No application-level operation (including administrative roles) MAY update or delete an existing audit log entry. Audit log entries MUST NOT contain sensitive field values (e.g., masked payment details) in plain text.
- **FR-015**: On successful local expense submission, the back-end API service MUST create a corresponding expense record in the configured D365 Finance expense module via the D365 OData API. The D365 record MUST include at minimum: expense category, amount, currency code, transaction date, and description.
- **FR-016**: The back-end service MUST authenticate to D365 using OAuth 2.0 / Azure AD client-credentials flow. Client secrets and certificates MUST be stored in Azure Key Vault and MUST NOT be embedded in application code, configuration files committed to source control, or exposed to the browser.
- **FR-017**: Each expense submission to the back-end MUST include a client-generated idempotency key. The back-end MUST use this key to prevent duplicate D365 records if the same request is retried. If D365 returns a duplicate-detection error, the back-end MUST resolve the existing D365 record ID and return it to the client as a successful response.
- **FR-018**: If the D365 API call fails (any non-success HTTP response or network timeout), the expense MUST be persisted in Azure SQL with a sync status of `D365_SYNC_PENDING` and the user MUST be shown a visible, non-dismissable error banner. The back-end MUST schedule an automatic retry with exponential back-off (initial interval: 30 s; maximum interval: 1 h; maximum retry attempts: configurable, default 5). Silent failures are prohibited. When all retry attempts are exhausted without success, the expense sync status MUST be updated to `D365_SYNC_FAILED` and an Azure Monitor alert MUST be raised to notify the operations team.
- **FR-019**: The expense form MUST be accessible only to authenticated users. Authentication MUST use Microsoft Entra ID (Azure AD) via the Microsoft Identity platform (MSAL / Microsoft.Identity.Web). Unauthenticated requests MUST be redirected to the Entra ID sign-in page. The employee number field MUST be pre-populated from the authenticated user's Entra ID profile claims (e.g., `employeeId` claim or equivalent) and rendered read-only. If the claim is absent, the field MUST be editable and required. Validation MUST reject any submission where the employee number is empty or contains non-alphanumeric characters (max 20 characters).
- **FR-020**: The expense form MUST include an expense type dropdown field populated from a configurable list that maps 1-to-1 to D365 expense categories. The list MUST be loaded from configuration (not hard-coded) so it can be updated without a code change. The expense type selected by the user MUST be passed as the expense category when creating the D365 record (FR-015). The field is required; the form MUST NOT submit without a selected expense type.
- **FR-021**: The expense form MUST include a receipt file attachment field. Receipt attachment is REQUIRED when the submitted amount exceeds a configurable threshold (default: 25.00); below the threshold it is optional. Accepted file types are JPEG, PNG, and PDF only. Maximum file size is 5 MB. Only one receipt attachment per expense is permitted. File type and size MUST be validated client-side immediately on file selection and server-side before processing. Invalid files MUST be rejected with a descriptive inline error; the form MUST NOT submit while an invalid file is selected.
- **FR-022**: Accepted receipt files MUST be uploaded to secure server-side storage (e.g., Azure Blob Storage with private access) by the back-end API. The resulting storage reference key MUST be saved with the expense record. Receipt files MUST NOT be stored in browser localStorage. If the receipt upload fails, the entire expense submission MUST be rolled back — no partial save is permitted.
- **FR-023**: All expense records MUST be persisted in Azure SQL Database via Entity Framework Core. The back-end API MUST be the sole writer to the database. Browser localStorage MUST NOT be used as a primary or fallback data store for expense records. The expense list displayed in the UI MUST be loaded from the back-end API (backed by Azure SQL), not from browser storage.
- **FR-024**: The application MUST expose a dedicated approver route (e.g., `/approvals`) restricted to users holding the `Approver` role (enforced server-side via ASP.NET Core policy-based authorisation backed by Entra ID group or app role claims). The route MUST return HTTP 403 for authenticated users without the approver role and MUST redirect unauthenticated users to sign-in.
- **FR-025**: The approver view MUST display all expenses with status `PENDING_APPROVAL`, showing for each: employee number, expense type, amount (formatted as currency), date, description, receipt preview or download link, and action buttons (Approve / Reject). The Reject action MUST allow the approver to optionally enter a free-text rejection reason (max 500 characters). On confirmation of either action, the expense status MUST be updated atomically with the audit log write per FR-013.
- **FR-026**: The application MUST expose an admin route (e.g., `/admin/sync`) restricted to users holding the `Admin` role (enforced server-side via ASP.NET Core policy-based authorisation backed by Entra ID app role claims). The admin view MUST list all expenses with sync status `D365_SYNC_FAILED`, showing expense ID, employee number, amount, date, failure reason, and failure timestamp. The admin MUST be able to trigger a manual re-sync for any individual `D365_SYNC_FAILED` expense. A successful manual re-sync MUST update the expense status to `D365_SYNCED` and record the D365 record ID. Each manual re-sync attempt MUST be audit-logged with the admin's identity, the expense ID, timestamp, and outcome.
- **FR-027**: The expense form MUST include a currency dropdown field populated from a configurable list of supported ISO 4217 currency codes (e.g., USD, GBP, EUR, AUD). The supported currency list MUST be configurable without a code change. The field is required; the form MUST NOT submit without a selected currency. The selected currency code MUST be passed to D365 as the `currencyCode` field when creating the expense record (FR-015). The expense list MUST display each expense's currency code alongside the formatted amount.

### Key Entities *(include if feature involves data)*

- **Expense**: Represents a single recorded expense. Key attributes: `id` (system-generated, unique), `employeeNumber` (alphanumeric, required, max 20 characters), `expenseType` (maps to a D365 expense category, required), `amount` (positive decimal, max 9,999,999.99, max 2 decimal places, required), `currencyCode` (ISO 4217, selected by the user from the configured supported list, required), `date` (calendar date, required), `description` (text, optional, max 150 characters), `receiptStorageKey` (reference to the uploaded receipt file in server-side storage; required when `amount` exceeds the configured receipt threshold), `syncStatus` (enum: `D365_SYNCED` | `D365_SYNC_PENDING` | `D365_SYNC_FAILED`), `d365RecordId` (populated on successful D365 sync). Persisted in Azure SQL Database.
- **Expense List**: The ordered collection of all recorded expenses for the authenticated user, retrieved from Azure SQL Database via the back-end API, sorted newest-first. Browser localStorage is NOT used as a data store for expenses.
- **ApprovalLog**: An immutable record of a single expense approval action. Key attributes: `id` (system-generated, unique), `expenseId` (reference to the affected Expense), `approverIdentity` (user identifier — MUST NOT be a sensitive value in plain text), `approverRole`, `action` (enum: `APPROVED` | `REJECTED` | `DENIED`), `rejectionReason` (optional, text, present only for `REJECTED`), `timestamp` (UTC ISO-8601), `outcome` (`SUCCESS` | `DENIED`). Stored in an append-only sink; no update or delete operations are permitted at the application level.
- **D365ExpenseRecord**: The representation of the expense record created in the D365 Finance expense module. Key attributes: `d365RecordId` (assigned by D365 on creation), `expenseCategory` (mapped from local expense data), `amount`, `currencyCode` (ISO 4217), `transactionDate`, `description`, `idempotencyKey` (client-generated, used to prevent duplicate creation), `syncStatus` (enum: `D365_SYNCED` | `D365_SYNC_PENDING` | `D365_SYNC_FAILED`). The `d365RecordId` is stored alongside the local Expense record once sync succeeds.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A user can open the page and successfully record a new expense in under 60 seconds on first use.
- **SC-002**: All entered expenses are visible in the list immediately after submission, with zero page reloads required.
- **SC-003**: Expense data survives a browser page reload — no entries are lost when the user refreshes.
- **SC-004**: The page achieves a Lighthouse Accessibility score of ≥ 90.
- **SC-005**: The page achieves a Lighthouse Performance score of ≥ 90.
- **SC-006**: Total uncompressed page weight (HTML + CSS + JS) stays within 200 KB.
- **SC-007**: 100% of interactive form elements are reachable and operable via keyboard alone.
- **SC-008**: Validation errors are shown without a page reload, and the user can correct and resubmit without losing previously entered valid data.
- **SC-009**: If localStorage is unavailable, a persistent error banner is visible within 500 ms of page load and the Add Expense form is non-interactive.
- **SC-010**: The expense list renders all entries (up to the practical localStorage storage limit) without pagination; no virtual scrolling or lazy-loading mechanism is required.
- **SC-011**: For every approval action (approve, reject, or denied attempt), an audit log entry is retrievable within 1 second of the action completing, containing the correct approver identity, role, expense ID, action type, UTC timestamp, and outcome.
- **SC-012**: No audit log entry can be modified or deleted via any application interface; attempts to do so MUST return an error and produce no state change.
- **SC-013**: Within 5 seconds of a successful local expense submission, a corresponding D365 expense record exists in the D365 Finance expense module with the correct category, amount, currency, date, and description.
- **SC-014**: If the D365 API call fails, a visible error banner is displayed to the user within 500 ms of the failure being detected. The expense is persisted locally with `D365_SYNC_PENDING` status; no expense data is silently lost.
- **SC-015**: No D365 record is duplicated when an idempotent retry of the same expense submission is made. The second call resolves and returns the previously created D365 record ID.
- **SC-019**: When all D365 sync retry attempts are exhausted, the expense sync status is updated to `D365_SYNC_FAILED` and an Azure Monitor alert is raised within 60 seconds of the final retry failure.
- **SC-020**: A user with the Admin role can trigger a manual re-sync for a `D365_SYNC_FAILED` expense from the admin view; on success the expense transitions to `D365_SYNCED` and the D365 record ID is recorded; each attempt is audit-logged.
- **SC-016**: A receipt attachment that is not JPEG, PNG, or PDF, or exceeds 5 MB, is rejected with a descriptive inline error before the form can be submitted; no network request is made for an invalid file.
- **SC-017**: When an expense amount exceeds the configured receipt threshold and no receipt is attached, the form cannot be submitted and an inline error is shown adjacent to the receipt field.
- **SC-018**: The employee number field is pre-populated and read-only when the authenticated user's profile contains an employee number; an unauthenticated user can edit the field and submission is blocked until a valid alphanumeric value of 1–20 characters is provided.

## Assumptions

- Single-user, single-device usage is the primary scenario; no multi-user or synchronisation requirements exist for this feature.
- Expense data is persisted server-side in Azure SQL Database via Entity Framework Core. The back-end API is the sole writer. Browser localStorage is not used for expense storage. If the back-end API is unavailable, the page displays an appropriate error state.
- Currency is selected per expense by the user from a configurable list of supported ISO 4217 currency codes. The supported list is stored in application configuration and is changeable without a code deployment. Multi-currency conversion is out of scope; D365 receives the selected currency code as-is.
- The application is an ASP.NET Core web application (Razor Pages) served from Azure App Service. There is no standalone static HTML file. All UI pages are Razor Pages rendered server-side; all data operations go through the back-end REST API. The back-end creates D365 records and returns the D365 record ID to the UI.
- D365 Finance is the system of record for expense management. The local data store (browser localStorage or equivalent) is a temporary cache and sync-status tracker, not the primary store.
- The back-end API service authenticates to D365 Finance using OAuth 2.0 / Azure AD client-credentials flow. The Azure AD application registration, client secret, and D365 environment URL are provided by the infrastructure team and stored in Azure Key Vault.
- A D365 expense category mapping is required. At minimum one default expense category must be configured; a user-selectable category dropdown is desirable but may be deferred.
- Full authentication is required via Microsoft Entra ID (Azure AD). All users must sign in before the expense form is accessible. The employee number is sourced from Entra ID profile claims where available. This supersedes any earlier assumption of open/anonymous access.
- No export, edit, or delete functionality is in scope for this initial version — recording and viewing expenses only. D365 record management (edit/delete) is performed within D365 directly; the app does not replicate D365 management UI.
- The expense type configurable list and the receipt amount threshold are stored in application configuration (e.g., `appsettings.json` or Azure App Configuration) and MUST be changeable without a code deployment.
- Server-side receipt storage (e.g., Azure Blob Storage) is provisioned by the infrastructure team. The back-end service is provided with the storage connection string / managed identity reference via Azure Key Vault.
- An expense approval workflow exists within this application. Submitted expenses move to `PENDING_APPROVAL` status. Users with the `Approver` Entra ID app role access a dedicated in-app approver view (`/approvals`) to review and action pending expenses. Approval state changes and denied access attempts always produce an audit log entry per FR-013 and FR-014.
- When all automatic D365 sync retries are exhausted, the expense is marked `D365_SYNC_FAILED`. An Azure Monitor alert is raised to notify the operations team. No expense data is silently discarded. A user with the `Admin` Entra ID app role can trigger a manual re-sync from the admin view (`/admin/sync`). Each manual re-sync attempt is audit-logged.
- The date field defaults to today's date for convenience but is editable by the user.
- No runtime dependencies (frameworks, libraries) are required; vanilla HTML, CSS, and JavaScript satisfy all requirements.
- Mobile-responsive layout is in scope using CSS only, with no JavaScript-based layout logic.
