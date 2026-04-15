# ADR 0005: Append-Only Audit Log

**Date**: 2026-04-10  
**Status**: Accepted

## Context
Approval decisions must be immutable to satisfy audit and compliance requirements.

## Decision
`ApprovalLog` records are inserted only via `IApprovalLogRepository.AddAsync`. No `Update` or `Delete` methods are exposed. The EF Core migration issues `REVOKE UPDATE` and `REVOKE DELETE` on `dbo.ApprovalLogs` from PUBLIC.

## Consequences
- Any attempt to UPDATE or DELETE an audit row will fail at the DB level
- The application interface does not expose mutation methods
- Tests validate this via reflection on the interface contract
