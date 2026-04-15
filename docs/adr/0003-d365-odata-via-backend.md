# ADR 0003: D365 Integration via Backend OData (Server-Side Only)

**Date**: 2026-04-10  
**Status**: Accepted

## Context
Connecting the browser directly to D365 would expose credentials and bypass the retry logic.

## Decision
All D365 calls are made server-side via `D365ExpenseClient` using OAuth2 client-credentials (MSAL). `Microsoft.Extensions.Http.Resilience` provides automatic retries with exponential back-off. Failures are tracked as `D365SyncPending` and retried by `D365SyncBackgroundService`.

## Consequences
- No D365 credentials in the browser
- Retry logic is centrally managed
- Admin re-sync UI provides manual override for `D365SyncFailed` records
