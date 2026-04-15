# ADR 0002: Azure SQL as Primary Store

**Date**: 2026-04-10  
**Status**: Accepted

## Context
The application needs a relational store for expenses, approval logs, and configuration.

## Decision
Use Azure SQL Database (production) and SQL Server LocalDB (development) via EF Core. SQLite in-memory is used in integration tests only.

## Consequences
- Full T-SQL support for REVOKE statements on `ApprovalLogs`
- AppDbContext + EF Core migrations manage schema lifecycle
- Integration tests use SQLite (minimal divergence since ordered results are sorted client-side)
