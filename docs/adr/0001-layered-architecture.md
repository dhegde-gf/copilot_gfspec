# ADR 0001: Layered / Clean Architecture

**Date**: 2026-04-10  
**Status**: Accepted

## Context
We needed a consistent, testable project structure for an ASP.NET Core expense management application.

## Decision
Adopt Clean Architecture with four layers:
- `Domain` — entities and enums; no external dependencies
- `Application` — use-case services and interfaces; depends on Domain only
- `Infrastructure` — EF Core, D365, Blob; implements Application interfaces
- `Web` — ASP.NET Core host; depends on Application + Infrastructure

## Consequences
- Clear dependency inversion: Application defines contracts, Infrastructure fulfils them
- Services are unit-testable via NSubstitute mocks without a running database
- Controllers and Razor Pages are thin orchestrators
