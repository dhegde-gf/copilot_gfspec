# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.0.0] — 2026-04-10 — Initial release of Expenses Landing Form

### Added
- Expense submission form (FR-001–FR-027) with mobile-first Razor Page
- Receipt upload to Azure Blob Storage (JPEG/PNG/PDF, max 5 MB; required above £25 threshold)
- D365 Finance OData integration with background retry and admin re-sync UI
- Approval workflow (Approve/Reject) with immutable audit log
- Microsoft Entra ID authentication with RBAC (`Expense.Approve`, `Expense.Admin`)
- REST API (`/api/expenses`, `/api/approvals`, `/api/admin/sync`, `/api/config`)
- Swashbuckle OpenAPI documentation
- EF Core migrations with Azure SQL (SQLite for integration tests)
- ApplicationInsights telemetry (`D365_SYNC_FAILED` event)
- 30 tests (unit + integration) — xUnit, NSubstitute, FluentAssertions
