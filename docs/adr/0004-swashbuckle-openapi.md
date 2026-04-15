# ADR 0004: Swashbuckle for OpenAPI Documentation

**Date**: 2026-04-10  
**Status**: Accepted

## Context
API consumers need accurate, up-to-date documentation without manual maintenance.

## Decision
Use Swashbuckle.AspNetCore 10.x to auto-generate OpenAPI v1 docs from XML doc comments and controller/response attributes. Swagger UI is served at `/swagger` in Development only.

## Consequences
- Documentation stays in sync with code
- `GenerateDocumentationFile=true` in Web.csproj; missing doc comments suppressed via `NoWarn=1591`
