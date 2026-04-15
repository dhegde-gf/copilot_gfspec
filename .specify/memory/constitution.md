<!--
SYNC IMPACT REPORT
==================
Version change: 2.2.0 → 2.3.1  [Patch — Technology Constraints rewritten to mandate strictly Microsoft stack]
Modified principles: None
Added sections:
  - Core Principle VI: Data Protection & Role-Based Access (sensitive data masking,
    RBAC for view/edit, encryption at rest and in transit, audit logging,
    PII/secret handling)
Amended sections (2.2.1 patch):
  - Development Workflow: added NON-NEGOTIABLE code review and approval rules,
    pull request requirements, approval thresholds, and direct-push prohibition
Amended sections (2.3.1 patch):
  - Technology Constraints: replaced with strictly Microsoft stack mandate;
    non-Microsoft runtime, cloud, IDE, DevOps, and data platform choices prohibited
Templates reviewed:
  - .specify/templates/plan-template.md       ✅ aligned — no changes needed
  - .specify/templates/spec-template.md       ✅ aligned — no changes needed
  - .specify/templates/tasks-template.md      ✅ aligned — no changes needed
  - .specify/templates/checklist-template.md  ✅ aligned — no changes needed
Follow-up TODOs:
  - README.md does not exist at project root; create one referencing this
    constitution and the C#/.NET Core stack.
-->

# C#/.NET Core Project Constitution

## Core Principles

### I. Clean Code (NON-NEGOTIABLE)

All code MUST follow clean code principles. This is the foundational quality
standard for the project and applies to every file committed.

- **Meaningful naming**: Variables, methods, classes, and namespaces MUST have
  descriptive, intention-revealing names. Abbreviations are prohibited unless
  they are universally understood domain terms.
- **Small focused methods**: Each method MUST do one thing. Methods exceeding
  20 lines SHOULD be refactored. Cyclomatic complexity per method MUST NOT
  exceed 10.
- **Single Responsibility Principle**: Every class and module MUST have exactly
  one reason to change. When a class accumulates multiple responsibilities, it
  MUST be split.
- **No dead code**: Unused classes, methods, variables, and commented-out code
  MUST be removed. Version control preserves history; the codebase MUST NOT
  serve as an archive.
- **Consistent formatting**: The project MUST enforce a single code style via
  `.editorconfig` and/or an analyzer (e.g., `dotnet format`). All committed
  code MUST pass formatting checks.
- **No magic numbers or strings**: Literal values MUST be extracted into named
  constants or configuration unless their meaning is self-evident in context.

**Rationale**: Clean code reduces defect density, accelerates onboarding, and
makes refactoring safe. Inconsistent or cluttered code compounds maintenance
cost over time.

### II. Responsive Design

All user-facing UI MUST be responsive and usable across device classes
(mobile, tablet, desktop).

- **Mobile-first approach**: Styles MUST be authored for mobile viewports first,
  then enhanced for larger screens via `min-width` media queries.
- **Fluid layouts**: Layouts MUST use relative units (`%`, `rem`, `vw/vh`,
  CSS Grid, Flexbox). Fixed pixel widths for layout containers are prohibited.
- **Breakpoints**: The project MUST define a consistent set of breakpoints
  (e.g., sm: 576px, md: 768px, lg: 992px, xl: 1200px). Arbitrary one-off
  media queries are prohibited unless justified.
- **Touch targets**: Interactive elements MUST have a minimum tap target size
  of 44×44 CSS pixels per WCAG 2.5.5.
- **Testing**: Every UI feature MUST be verified at mobile, tablet, and desktop
  widths before it is marked done.

**Rationale**: Users access web applications from diverse devices. A
mobile-first responsive approach ensures usability without maintaining
separate layouts per device class.

### III. Minimal Dependencies (NON-NEGOTIABLE)

External (third-party) NuGet packages MUST be kept to a minimum. Built-in
.NET libraries MUST be preferred over third-party alternatives unless there
is a documented, compelling justification.

- Every new third-party NuGet package MUST be justified in writing in the
  feature spec's Assumptions section before it is added.
- Justification MUST include: (a) what built-in alternative was considered,
  (b) why it was insufficient, and (c) the maintenance/license risk of the
  chosen package.
- Transitive dependency bloat MUST be monitored. Running `dotnet list package
  --include-transitive` SHOULD be part of periodic reviews.
- Dev-only dependencies (test frameworks, analyzers, code generators) are
  exempt from justification but MUST remain in the appropriate dependency
  group and MUST NOT ship in production builds.

**Rationale**: Every external dependency introduces supply-chain risk, version
conflicts, and long-term maintenance obligations. The .NET BCL is extensive;
leveraging it reduces attack surface and keeps the project self-contained.

### IV. C# Best Practices

All C# code MUST follow idiomatic patterns and modern language features.
These practices complement Principle I (Clean Code) with C#-specific guidance.

#### Async / Await
- All I/O-bound operations (database, HTTP, file system) MUST be async.
- `async void` is prohibited except for event handlers. All async methods
  MUST return `Task` or `Task<T>` (or `ValueTask` / `ValueTask<T>` when
  allocation-sensitive).
- `ConfigureAwait(false)` SHOULD be used in library code. In ASP.NET Core
  controllers and Razor pages it may be omitted.
- Blocking on async code (`Task.Result`, `.Wait()`, `.GetAwaiter().GetResult()`)
  is prohibited. Use `await` throughout the call chain.

#### Nullable Reference Types
- Nullable reference types MUST be enabled project-wide
  (`<Nullable>enable</Nullable>` in `.csproj`).
- Null-forgiving operator (`!`) is prohibited unless accompanied by an inline
  comment explaining why the value is guaranteed non-null.
- Use guard clauses (`ArgumentNullException.ThrowIfNull`) at public API
  boundaries. Internal methods may rely on nullable annotations.

#### LINQ
- Prefer LINQ over manual `for`/`foreach` loops for filtering, projection,
  and aggregation when it improves readability.
- Avoid deeply nested or excessively chained LINQ. If a LINQ expression
  exceeds 3–4 chained calls, extract into a well-named method.
- Prefer method syntax over query syntax for consistency.
- Be aware of deferred execution: materialise with `.ToList()` or
  `.ToArray()` when the result will be enumerated multiple times.

#### Exception Handling
- Do NOT catch `System.Exception` or `System.SystemException` unless
  re-throwing or at the application boundary (global error handler).
- Catch the most specific exception type possible.
- Never swallow exceptions silently. Every catch block MUST either log, throw,
  or return a meaningful error.
- Use exception filters (`when`) to narrow catch scope where appropriate.
- Prefer result/option patterns (e.g., `bool TryX(out T result)`) over
  exceptions for expected failure paths.

#### Dependency Injection
- Constructor injection is the only permitted DI pattern. Service-locator
  anti-pattern (`IServiceProvider.GetService<T>()` inside business logic)
  is prohibited.
- Register services with the narrowest lifetime that is correct:
  `Transient` → `Scoped` → `Singleton`. Default to `Scoped` for
  request-bound services in ASP.NET Core.
- Avoid injecting more than 4 dependencies into a single constructor. If
  exceeded, refactor responsibilities per Principle I (SRP).

#### Disposable Resources
- All `IDisposable` / `IAsyncDisposable` objects MUST be consumed inside
  `using` declarations or `using` blocks.
- Classes owning unmanaged resources MUST implement the dispose pattern
  correctly (implement `IDisposable`, suppress finaliser when disposed).
- Prefer `await using` for async disposables (e.g., `DbContext`,
  `HttpResponseMessage`).

#### Immutability & Records
- Prefer `record` types for DTOs, value objects, and data-transfer models.
- Use `init`-only setters and `required` properties where mutation after
  construction is not needed.
- Prefer `IReadOnlyList<T>` and `IReadOnlyDictionary<TKey, TValue>` for
  public API return types over mutable collections.

#### Naming Conventions
- `PascalCase` for public/protected members, types, namespaces, and methods.
- `_camelCase` (underscore prefix) for private fields.
- `camelCase` for local variables and parameters.
- `I` prefix for interfaces (e.g., `IExpenseService`).
- `Async` suffix for all async methods (e.g., `GetExpensesAsync`).
- Boolean properties/variables MUST read as predicates
  (e.g., `IsValid`, `HasPermission`, `CanSubmit`).

#### String Handling
- Use string interpolation (`$"..."`) over `string.Format` or concatenation.
- Use `StringComparison.OrdinalIgnoreCase` (or the appropriate comparer) for
  all string comparisons. Never rely on default culture-sensitive comparison
  unless explicitly required.
- Use `string.IsNullOrWhiteSpace` over `string.IsNullOrEmpty` unless empty
  strings with whitespace are intentionally valid.

**Rationale**: Idiomatic C# leverages the language's type system and runtime
to prevent entire categories of bugs (null-reference, resource leaks, race
conditions). Consistent patterns make code reviewable and reduce cognitive
load.

### V. Mandatory Documentation (NON-NEGOTIABLE)

Every component in the codebase MUST be documented. Documentation is a
first-class deliverable, not an afterthought. A feature is not complete
until its documentation is written and accurate.

#### XML Doc Comments
- All `public` and `protected` types (classes, records, interfaces, enums,
  structs) MUST have `<summary>` XML doc comments.
- All `public` and `protected` members (methods, properties, constructors,
  indexers, events) MUST have `<summary>` XML doc comments.
- Method parameters MUST be documented with `<param>` when their purpose is
  not immediately obvious from the name and type alone.
- Return values MUST be documented with `<returns>` when the return type and
  method name do not fully describe the result.
- Exceptions that a method can throw MUST be documented with `<exception>`.
- Enable XML documentation generation in every `.csproj`:
  `<GenerateDocumentationFile>true</GenerateDocumentationFile>`.
  Warning CS1591 (missing XML comment) MUST be treated as an error.

#### Repository & Project-Level Documentation
- A `README.md` MUST exist at the repository root. It MUST cover:
  - Project purpose and overview.
  - Prerequisites and local setup steps (`dotnet` SDK version, config).
  - How to build (`dotnet build`), test (`dotnet test`), and run
    (`dotnet run`).
  - Link to the architecture overview or ADR log.
- Each project (`.csproj`) in a multi-project solution MUST have its own
  `README.md` or a `## <ProjectName>` section in the root README
  describing its responsibility.

#### Architecture Decision Records (ADRs)
- Non-trivial technical decisions (framework choice, pattern adoption,
  dependency justification per Principle III) MUST be recorded as ADRs
  in `docs/adr/` using the format `NNNN-short-title.md`.
- An ADR MUST include: title, status (Proposed / Accepted / Deprecated),
  context, decision, and consequences.

#### Inline Comments
- Inline comments MUST explain *why*, never *what*. Code that describes
  itself (per Principle I) requires no restatement in prose.
- Every `// TODO:` MUST reference an issue or ticket number
  (e.g., `// TODO: #42 — replace with EF query`). Untracked TODOs are
  prohibited.
- Every `// HACK:` or workaround MUST explain the root cause and include
  a plan to resolve it.

#### API Documentation
- If the project exposes an HTTP API, Swagger/OpenAPI documentation MUST
  be enabled (e.g., via `Swashbuckle.AspNetCore`) and kept accurate.
- Every API endpoint MUST have `<summary>`, `<param>`, `<returns>`, and
  `<response>` XML comments that Swashbuckle can consume.
- The generated OpenAPI spec MUST be committed to source control and
  reviewed as part of each PR that changes an endpoint.

#### Changelog
- A `CHANGELOG.md` MUST be maintained at the repository root following
  the [Keep a Changelog](https://keepachangelog.com) format.
- Every PR that changes public behaviour (new feature, bug fix, breaking
  change) MUST include a corresponding changelog entry under `[Unreleased]`.

**Rationale**: Undocumented code becomes a knowledge silo. XML doc comments
enable IDE tooltips and generated API references. ADRs prevent repeated
debates over past decisions. An accurate README is the entry point for every
new contributor.

### VI. Data Protection & Role-Based Access (NON-NEGOTIABLE)

Sensitive data MUST be protected at every layer of the system. Access to view
or modify any data MUST be governed by explicit role-based access control
(RBAC). Security is not optional and MUST NOT be deferred to a later sprint.

#### Sensitive Data Masking
- Sensitive fields (passwords, payment details, national ID numbers, API keys,
  tokens, and any field classified as PII under applicable regulations) MUST
  NEVER be rendered in plain text in the UI, logs, error messages, or API
  responses.
- Masking rules MUST be applied at the data-access or serialisation layer,
  not only in the UI, so that all output paths are covered.
- Partial masking (e.g., last 4 digits of a card number) is acceptable where
  the specification explicitly requires it; the masking level MUST be
  documented in the feature spec.
- Logging frameworks MUST be configured to redact sensitive properties
  (e.g., via destructuring policies in Serilog or equivalent). Raw sensitive
  values MUST NOT appear in any log sink.
- Secrets (connection strings, API keys, certificates) MUST be stored in a
  secrets manager (e.g., Azure Key Vault, .NET User Secrets for local dev)
  and MUST NOT be committed to source control.

#### Role-Based Access Control
- Every feature that exposes data or actions MUST define, in its spec, the
  roles permitted to: (a) **view** the data, and (b) **edit / mutate** the
  data. A feature MUST NOT ship without these role assignments documented.
- RBAC MUST be enforced server-side on every API endpoint and query. Client-
  side-only access checks are insufficient and prohibited as the sole guard.
- Use ASP.NET Core's built-in authorisation framework (`[Authorize]`,
  `[Authorize(Roles = "...")]`, policy-based authorisation). Custom
  authorisation middleware MAY be added only with justification per Principle III.
- The principle of least privilege MUST be applied: roles and permissions
  MUST grant only the access strictly required to fulfil a user's function.
  Overly permissive roles (e.g., granting edit rights to view-only users) are
  prohibited.
- Role assignments MUST be managed outside the application (e.g., via an
  identity provider, database role table, or configuration) and MUST NOT be
  hard-coded in business logic.
- Elevated operations (bulk delete, data export, administrative config
  changes) MUST require a dedicated administrative role and MUST be audit-logged
  (see Audit Logging below).

#### Encryption
- All data in transit MUST use TLS 1.2 or higher. HTTP (non-TLS) endpoints
  are prohibited in any environment beyond local development.
- Sensitive data at rest (PII, credentials, health data) MUST be encrypted
  using industry-standard algorithms (AES-256 or equivalent). The encryption
  strategy MUST be documented in the relevant ADR.
- Encryption keys MUST be managed by a dedicated key management service and
  MUST NOT be stored alongside the encrypted data.

#### Audit Logging
- All access to sensitive data and all mutating operations (create, update,
  delete) on sensitive entities MUST produce an audit log entry containing:
  user identity, role, action, affected resource/ID, timestamp (UTC), and
  outcome (success / failure).
- Audit logs MUST be stored in a tamper-evident, append-only sink separated
  from the application database.
- Audit logs MUST NOT contain sensitive field values in plain text; refer to
  resource IDs and metadata only.

**Rationale**: Data breaches and unauthorised access are among the highest-
impact risks a system faces. Masking and server-side RBAC close the most
common attack vectors. Audit logging provides the accountability trail
required for compliance and incident response.

## Technology Constraints (NON-NEGOTIABLE — Strictly Microsoft Stack)

All technology choices MUST be from the Microsoft ecosystem. Non-Microsoft
runtimes, cloud providers, platforms, IDEs, and DevOps tooling are
**prohibited** unless no Microsoft equivalent exists and the exception is
approved via the ADR process (Principle V) and constitution amendment.

### Language & Runtime
- **Language**: C# exclusively. No Python, Java, Go, Ruby, PHP, or other
  languages are permitted in application code.
- **Runtime**: .NET 8 (current LTS) or later. Full .NET Framework is
  prohibited. Mono and non-Microsoft .NET distributions (e.g., Xamarin
  standalone, non-MS forks) are prohibited.
- **Package manager**: NuGet exclusively. npm packages are permitted only for
  front-end build tooling and MUST NOT introduce server-side non-.NET
  runtimes (e.g., Node.js as a server).

### Application Framework
- **Web framework**: ASP.NET Core (Razor Pages, MVC, or Minimal API).
  Non-Microsoft web frameworks (Express, FastAPI, Spring, etc.) are
  prohibited.
- **UI components (server-rendered)**: Razor / Blazor (Server or WASM).
  Non-Microsoft UI frameworks (React, Angular, Vue, etc.) are permitted only
  as thin client-side enhancements and MUST NOT replace server-rendered
  Blazor/Razor as the primary UI layer.
- **Real-time**: SignalR. Non-Microsoft WebSocket libraries are prohibited.
- **Background processing**: .NET hosted services or Azure Functions (.NET
  isolated worker). Third-party job schedulers (Hangfire, Quartz.NET) require
  justification per Principle III; non-.NET schedulers are prohibited.

### Data & Storage
- **ORM**: Entity Framework Core. Dapper is acceptable for
  performance-critical raw queries with written justification per Principle III.
  Non-Microsoft or non-.NET ORMs are prohibited.
- **Relational database**: Microsoft SQL Server or Azure SQL. PostgreSQL,
  MySQL, SQLite (non-test), and other non-Microsoft engines are prohibited in
  production. SQLite is permitted in test and local-development contexts only.
- **NoSQL / document store**: Azure Cosmos DB only. MongoDB, DynamoDB, and
  other non-Microsoft document stores are prohibited.
- **Blob / file storage**: Azure Blob Storage only. AWS S3, Google Cloud
  Storage, and other non-Microsoft object stores are prohibited.
- **Caching**: Azure Cache for Redis (Microsoft-managed) or
  `IMemoryCache`/`IDistributedCache` (in-process). Non-Microsoft cache
  backends are prohibited.
- **Message bus / queue**: Azure Service Bus or Azure Storage Queues only.
  RabbitMQ, Kafka, AWS SQS, and other non-Microsoft brokers are prohibited.

### Identity & Security
- **Identity provider**: Microsoft Entra ID (Azure Active Directory).
  Auth0, Okta, Keycloak, and other non-Microsoft providers are prohibited.
- **Authentication protocols**: Microsoft.Identity.Web / MSAL for OAuth 2.0
  and OpenID Connect. Non-Microsoft auth libraries are prohibited.
- **Secrets management**: Azure Key Vault. HashiCorp Vault, AWS Secrets
  Manager, and other non-Microsoft secrets managers are prohibited.

### Cloud & Infrastructure
- **Cloud provider**: Microsoft Azure exclusively. AWS, Google Cloud,
  and other non-Microsoft cloud providers are prohibited.
- **Compute**: Azure App Service, Azure Functions (isolated .NET worker),
  Azure Container Apps, or Azure Kubernetes Service (AKS). Non-Azure compute
  targets (Heroku, Vercel, Netlify server functions, etc.) are prohibited.
- **Container registry**: Azure Container Registry (ACR). Docker Hub and
  other non-Microsoft registries are prohibited for production images.
- **Infrastructure as Code**: Azure Bicep or Azure Resource Manager (ARM)
  templates. Terraform is acceptable if the provider is exclusively
  `hashicorp/azurerm`. Pulumi with the Azure provider is acceptable.
  AWS CDK, Google Deployment Manager, and non-Azure IaC targets are
  prohibited.
- **DNS / CDN**: Azure DNS and Azure Front Door / Azure CDN. Non-Microsoft
  DNS and CDN providers are prohibited.

### DevOps & Tooling
- **Source control**: Azure DevOps Repos or GitHub (Microsoft-owned).
  GitLab, Bitbucket, and other non-Microsoft Git hosts are prohibited.
- **CI/CD**: Azure Pipelines or GitHub Actions. Jenkins, CircleCI,
  Travis CI, and other non-Microsoft CI/CD platforms are prohibited.
- **Artifact feed**: Azure Artifacts. JFrog Artifactory and other
  non-Microsoft artifact stores are prohibited.
- **IDE**: Visual Studio or Visual Studio Code (both Microsoft products).
  JetBrains Rider and other non-Microsoft IDEs are permitted for individual
  developer preference but MUST NOT drive tooling or build decisions.
- **Code style enforcement**: `.editorconfig` + `dotnet format`.
  `dotnet format` MUST pass with zero warnings before code is merged.
- **Static analysis**: Roslyn Analyzers (.NET built-in) and/or
  Microsoft-provided rule sets. Third-party analysers require justification
  per Principle III.

### Monitoring & Observability
- **APM / telemetry**: Azure Monitor + Application Insights. Datadog,
  New Relic, Splunk, and other non-Microsoft observability platforms are
  prohibited without an approved ADR exception.
- **Logging**: Microsoft.Extensions.Logging with Serilog or NLog as
  structured log sinks writing to Application Insights or Azure Log Analytics.
  Non-Azure log destinations are prohibited in production.

### Exception Process
Any deviation from the Microsoft-stack mandate MUST follow this process:
1. Document the gap (no suitable Microsoft product exists or the Microsoft
   product's limitations are severe) in an ADR under `docs/adr/`.
2. Raise the exception as a constitution amendment PR (MINOR bump minimum).
3. Obtain the required approvals per the Code Review & Approval rules.
4. Record the approved exception in this section explicitly by name.

**Rationale**: A single-vendor Microsoft stack maximises integration
cohesion (Entra ID, Azure services, .NET SDK), reduces credential and
configuration surface area, simplifies compliance (Microsoft cloud
certifications), and ensures that the team's tooling, support, and
licensing are aligned with a single vendor relationship.

## Development Workflow

- **Local dev**: `dotnet run` for application startup; `dotnet watch` for
  hot-reload during development. No external tooling required beyond the
  .NET SDK.
- **Testing**: `dotnet test` MUST pass before any feature is marked done.
  Code coverage reports SHOULD be generated for non-trivial features.
- **Quality gate**:
  - `dotnet format --verify-no-changes` MUST pass.
  - All compiler warnings MUST be resolved (TreatWarningsAsErrors encouraged).
  - No new unjustified third-party packages added (Principle III).

### Code Review & Approval (NON-NEGOTIABLE)

No code MAY be merged into any shared branch (`main`, `develop`, or any
release branch) without passing through a formal pull request (PR) process.
Direct pushes to shared branches are **prohibited** without exception.

**Pull Request requirements**:
- Every change MUST be submitted as a pull request targeting the appropriate
  base branch.
- The PR description MUST include: (a) a summary of what changed and why,
  (b) a link to the related spec or task, and (c) steps to test / verify.
- The PR MUST be linked to the corresponding feature branch following the
  `speckit.git.feature` naming convention.

**Approval requirements**:
- A minimum of **one approval** from a team member other than the PR author
  is required before merging. On teams of three or more, **two approvals**
  are required.
- The approver MUST verify every item in the code review checklist below
  before approving. Rubber-stamp approvals (approval without review) are
  prohibited.
- The author MUST NOT self-merge, even with sufficient approvals, unless
  they are the sole contributor on the project and that exception is
  documented in the PR description.

**Review scope — the reviewer MUST confirm**:
- All quality gate checks pass (tests green, format clean, no warnings).
- Clean code standards met (naming, SRP, no dead code) — Principle I.
- Responsive design verified at mobile/tablet/desktop for any UI change — Principle II.
- No new unjustified NuGet dependencies — Principle III.
- C# best practices followed (async, nullability, DI, disposables) — Principle IV.
- All new public/protected members are documented with XML comments — Principle V.
- Changelog entry present if public behaviour changed — Principle V.
- Tests cover the acceptance scenarios defined in the spec.

**Post-approval**:
- All review comments MUST be resolved (or explicitly deferred with a
  tracked issue) before merging.
- Merging MUST use a **squash merge** or **merge commit** strategy as agreed
  by the team; rebase-only is acceptable if the team opts in and documents
  the decision in an ADR.
- After merging, the feature branch MUST be deleted.

- **Complexity violations**: Any deviation from a principle MUST be logged in
  plan.md's Complexity Tracking table with rationale and rejected alternatives.
- **Spec Kit workflow**: `speckit.specify` → `speckit.clarify` → `speckit.plan`
  → `speckit.tasks` → `speckit.implement`. Deviation MUST be documented.
- **Feature branches**: Follow sequential naming via `speckit.git.feature`
  (e.g., `001-feature-name`). Spec artifacts live under
  `specs/###-feature-name/`.

## Governance

This constitution supersedes all other project practices and informal
agreements. When a conflict arises between this document and any other
source, this document takes precedence.

**Amendment Procedure**:
1. Propose the amendment as a pull request modifying this file.
2. Increment the version per semantic versioning rules:
   - MAJOR: Principle removal or redefinition.
   - MINOR: New principle or section added; material expansion of existing one.
   - PATCH: Clarifications, wording fixes, non-semantic refinements.
3. Update the `Last Amended` date to the merge date.
4. Propagate changes to impacted templates in the same PR.
5. Record the amendment rationale in the Sync Impact Report comment above.

**Compliance Review**: Revisit this constitution at the start of each new
feature to confirm it still reflects project intent.

**Version**: 2.3.1 | **Ratified**: 2026-04-09 | **Last Amended**: 2026-04-10
