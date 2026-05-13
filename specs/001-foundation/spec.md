# Feature Specification: Spec 000 — Foundation

**Feature Branch**: `001-foundation`
**Created**: 2026-05-13
**Status**: Draft
**Input**: User description: "Phase 1 — MVP Foundation Spec 000 — Foundation ONLY"
**Roadmap reference**: `ROADMAP.md` → Phase 1 → Spec 000 — Foundation

## Clarifications

### Session 2026-05-13

- Q: How should EF Core migrations be applied — automatically at API startup, or via a manual command? → A: Manual command (`dotnet ef database update`) on first run and after pulling new migrations; the API MUST NOT auto-apply migrations at startup.
- Q: How is CORS configured for the API? → A: Single allow-list loaded from `appsettings` in every environment; missing or empty allow-list MUST cause startup failure (no environment-conditional permissive default).
- Q: What is the JWT access-token lifetime in Foundation (no refresh tokens until Spec 007)? → A: 8 hours (configurable). Tightened to 15–60 minutes once Spec 007 introduces refresh-token rotation.
- Q: What password policy does Foundation enforce? → A: Minimum length 10; require at least one digit and one lowercase letter; no required uppercase or special character (NIST 800-63B aligned). Breached-password screening is deferred to Spec 007.
- Q: What API versioning convention does Foundation establish? → A: URL prefix `/api/v1/...` on every endpoint from day one (e.g., `/api/v1/health`, `/api/v1/whoami`, `/api/v1/auth/register`).

## User Scenarios & Testing *(mandatory)*

> The "user" for this spec is the **TrackFlow development team**. Foundation is enabling infrastructure: nothing here is end-user facing, but every later spec is blocked until this is done. Each user story below is an independently demonstrable slice of the foundation.

### User Story 1 — Backend solution builds and serves a health endpoint backed by SQL Server (Priority: P1)

A developer can clone the repository, restore packages, build the entire backend solution, run the API, and receive a successful health check response that proves the API reaches the SQL Server database.

**Why this priority**: Without a buildable, runnable backend that talks to the database, no other spec in Phase 1 can start. This is the minimum useful slice of the foundation and is sufficient to demonstrate that the Onion architecture, EF Core wiring, and DI composition root all work end-to-end.

**Independent Test**: From a fresh clone, run the documented setup commands. Confirm the API process starts, returns `200 OK` from `/api/v1/health`, and that the health payload reports a successful database connectivity check. No other feature work needed.

**Acceptance Scenarios**:

1. **Given** a fresh clone of the repository and a reachable SQL Server instance, **When** the developer runs the documented "first run" commands, **Then** the API starts on its configured port without errors and `/api/v1/health` returns `200 OK` with a body indicating the database connection is healthy.
2. **Given** the API is running but the SQL Server is unreachable, **When** `/api/v1/health` is called, **Then** the endpoint returns a non-success status with a clear, structured payload identifying the failed dependency.
3. **Given** the solution has been built once, **When** the developer adds a new project reference that would violate the inward dependency rule (e.g., Domain → Infrastructure), **Then** the build fails with a clear analyzer error.

---

### User Story 2 — A developer can register and obtain a JWT against the API (Priority: P2)

A developer can call a placeholder identity endpoint to create a user account and receive a JSON Web Token, then call a protected endpoint with that token and have it accepted.

**Why this priority**: Authentication wiring is the second piece every later spec depends on. The frontend shell (Spec 001) and every entity-owning spec require a working JWT flow. Doing this in the Foundation spec prevents auth being re-discovered during feature work.

**Independent Test**: With the API running, POST a registration payload to the identity endpoint, capture the returned JWT, then call a protected `/api/v1/whoami` (or equivalent) endpoint with the token in the `Authorization` header and confirm the user identity is returned.

**Acceptance Scenarios**:

1. **Given** the API is running and the Identity schema is migrated, **When** a developer registers a new user with a valid email and password, **Then** the response contains a JWT and the user is persisted with a GUID primary key, `UpdatedAt` timestamp, and `IsDeleted = false`.
2. **Given** a valid JWT, **When** a developer calls a protected endpoint with `Authorization: Bearer <token>`, **Then** the request succeeds and the response identifies the authenticated user.
3. **Given** an invalid or missing JWT, **When** a developer calls a protected endpoint, **Then** the request is rejected with `401 Unauthorized` and no information is leaked about why.

---

### User Story 3 — A developer can run all test suites per layer (Priority: P3)

A developer can run the test command and see the Domain, Application, and API test projects build and execute, each with at least one smoke test that passes.

**Why this priority**: Test discipline (Constitution Principle VI) is non-negotiable, and downstream specs are required to add layer-appropriate tests. The Foundation must prove the test plumbing works before feature specs add tests on top of it.

**Independent Test**: Run the documented test command from the repo root. All three test projects build, all smoke tests pass, and the output clearly identifies which layer each test belongs to.

**Acceptance Scenarios**:

1. **Given** the solution has been built, **When** the developer runs the documented test command, **Then** the test runner discovers all three layer test projects and reports a pass for each smoke test.
2. **Given** the API test project, **When** a smoke integration test runs, **Then** it boots the API against a real (or test-instance) SQL Server, exercises `/api/v1/health`, and asserts a success response — without mocking persistence.
3. **Given** the Domain test project, **When** a smoke unit test runs, **Then** it instantiates a domain value object or entity and verifies an invariant — with zero mocks and zero references to Infrastructure.

---

### User Story 4 — The frontend scaffold renders with Design OS tokens and fonts (Priority: P3)

A developer can start the frontend dev server, open the application in a browser, and see a placeholder page that uses the Design OS color tokens (violet/amber/slate) and the three required fonts (Space Grotesk, Inter, JetBrains Mono).

**Why this priority**: The Shell spec (001) needs a working frontend scaffold to wire components into. Foundation must prove that the build toolchain, Tailwind v4 configuration, font loading, and `product-plan/` import paths all work — so Spec 001 doesn't start by debugging tooling.

**Independent Test**: Start the frontend dev server, navigate to the root URL, and visually confirm: page renders, headings use Space Grotesk, body uses Inter, any numeric monospace sample uses JetBrains Mono, and a violet accent appears.

**Acceptance Scenarios**:

1. **Given** a fresh clone, **When** the developer runs the documented frontend setup and start commands, **Then** the dev server starts and serves a placeholder page within a reasonable time.
2. **Given** the placeholder page is loaded, **When** the developer inspects the rendered output, **Then** the three Design OS fonts are correctly loaded and the violet/amber/slate tokens are present in the CSS.
3. **Given** the frontend project, **When** the developer imports a component from `product-plan/`, **Then** the import resolves without modification to `product-plan/`.

### Edge Cases

- **First-run database**: EF Core migrations MUST be applied via the documented `dotnet ef database update` command. The API MUST NOT auto-apply migrations at startup. A developer running the API against an empty (un-migrated) database MUST receive a clear failure message identifying the missing migrations.
- **Missing JWT secret**: If the JWT signing secret is missing from configuration, the API MUST fail fast at startup with a clear error — never silently fall back to an insecure default.
- **Architecture rule violation**: A pull request that adds a forbidden project reference (e.g., Domain referencing EF Core) MUST be blocked at build time by an analyzer or `.editorconfig` rule, not discovered during review.
- **Soft-delete enforcement**: An entity query that does not honor `IsDeleted = false` is a defect; the foundation MUST provide a single, opt-out place where this filter is applied.
- **Time zone**: All `UpdatedAt` timestamps MUST be stored in UTC; local time leaking into persistence is a defect.

## Requirements *(mandatory)*

### Functional Requirements

**Solution structure**

- **FR-001**: The backend solution MUST contain exactly four production projects: Domain, Application, Infrastructure, and API.
- **FR-002**: Project references MUST enforce the Onion / Clean Architecture inward-pointing dependency rule. Domain MUST reference no other TrackFlow project; Application MUST reference only Domain; Infrastructure and API MUST reference Application and Domain (and Infrastructure for the API).
- **FR-003**: The solution MUST contain one xUnit test project per testable layer: Domain.Tests, Application.Tests, API.Tests.

**Dependency Injection**

- **FR-004**: Each layer MUST expose its registrations through a dedicated extension method (e.g., `AddApplicationServices`, `AddInfrastructureServices`).
- **FR-005**: The API composition root MUST be the only place that wires the layer registration extensions together.
- **FR-006**: No production code MUST use the `new` keyword to construct an injectable service.

**Persistence**

- **FR-007**: The Infrastructure layer MUST configure Entity Framework Core against SQL Server.
- **FR-008**: An initial EF Core migration MUST exist that creates the ASP.NET Core Identity schema. Migrations MUST be applied via the documented `dotnet ef database update` command; the API MUST NOT auto-apply migrations at startup.
- **FR-009**: Every persistent entity defined now or later MUST use a GUID primary key, an `UpdatedAt` timestamp stored in UTC, and a boolean `IsDeleted` flag for soft-delete.
- **FR-010**: A single mechanism MUST apply the `IsDeleted = false` filter to all entity queries by default, with a documented opt-out.

**Authentication**

- **FR-011**: ASP.NET Core Identity MUST be configured with the application user store backed by EF Core / SQL Server.
- **FR-012**: The API MUST issue JWTs on successful registration and login and accept JWTs on protected endpoints.
- **FR-013**: The JWT signing secret, issuer, audience, and access-token lifetime MUST be loaded from configuration; the API MUST fail at startup if any of these are missing.
- **FR-014**: A `/api/v1/whoami` (or equivalent) protected endpoint MUST exist for verifying the JWT flow end-to-end.
- **FR-025**: The JWT access-token lifetime in Foundation MUST be 8 hours. Refresh tokens are out of scope and are deferred to Spec 007.
- **FR-026**: The Identity password policy MUST require a minimum length of 10 characters, at least one digit, and at least one lowercase letter. Uppercase and non-alphanumeric characters MUST NOT be required. Breached-password screening is out of scope and is deferred to Spec 007.

**API surface**

- **FR-024**: CORS MUST be configured with an explicit allow-list of permitted origins loaded from `appsettings` in every environment. A missing or empty allow-list MUST cause startup failure. No environment-conditional permissive default (e.g., wildcard in Development) is permitted.
- **FR-027**: Every API endpoint MUST be exposed under the URL prefix `/api/v1/...`. Routes outside this prefix (other than framework essentials such as OpenAPI/Swagger) are not permitted.

**Observability and validation**

- **FR-015**: Serilog MUST be the configured logger and MUST write structured logs to the console at minimum.
- **FR-016**: FluentValidation MUST be wired into the request pipeline so DTO validators are invoked before controllers execute.
- **FR-017**: A `/api/v1/health` endpoint MUST exist that reports liveness and database connectivity in a structured payload.

**Frontend scaffold**

- **FR-018**: The frontend project MUST be scaffolded with React 18+, TypeScript, and Tailwind CSS v4.
- **FR-019**: The frontend MUST load the three Design OS fonts (Space Grotesk, Inter, JetBrains Mono) and expose the violet/amber/slate color tokens.
- **FR-020**: The frontend MUST be able to import components from `product-plan/` without modifying `product-plan/`.

**Tooling and discipline**

- **FR-021**: An `.editorconfig` file MUST be present and applied to all source files.
- **FR-022**: Analyzer rules MUST fail the build when an inward-dependency violation is introduced into the solution.
- **FR-023**: The repository MUST document the first-run commands needed to build, migrate, run, and test, in a place a new developer can find without prior context.

### Key Entities

- **Application User** — Identity-managed account. Carries the contract attributes every TrackFlow entity will share: GUID primary key, `UpdatedAt` (UTC), `IsDeleted` flag.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A new developer, given the repository URL and a reachable SQL Server, can go from clone to a successful `/api/v1/health` response in under 15 minutes following only the documented setup steps.
- **SC-002**: All four backend projects and all three test projects build with zero warnings on the first build after clone.
- **SC-003**: All foundation smoke tests pass on the first test run after a clean build, with at least one passing test in each layer's test project.
- **SC-004**: A developer can register a user and reach a protected endpoint with the returned JWT in fewer than five HTTP calls, using only the API documentation.
- **SC-005**: An attempted inward-dependency violation (e.g., adding a Domain reference to Infrastructure) is blocked by the build before any reviewer sees the change.
- **SC-006**: The frontend dev server starts and renders the placeholder page with the three Design OS fonts loaded and the violet accent visible in under 60 seconds from first start.
- **SC-007**: When SQL Server is unreachable, the API still starts, but `/api/v1/health` reports the failure clearly in its structured payload within 2 seconds of the request.

## Assumptions

- A developer has the .NET 9 SDK, Node.js (LTS at time of execution), and access to a SQL Server instance (local LocalDB, container, or remote) before running setup.
- The Design OS export in `product-plan/` is treated as read-only for the duration of this spec (Constitution Principle VII).
- Identity, JWT, EF Core, Serilog, FluentValidation, and xUnit are the locked stack per `constitution.md`; this spec does not propose substitutes.
- Email verification, password reset, two-factor auth, refresh-token rotation, and account lockout are explicitly **out of scope** here and are deferred to Spec 007 — Auth Hardening (Phase 2).
- Containerization, CI/CD pipelines, and deployment automation are out of scope and are deferred to Spec 010 — Deployment.
- Multi-tenancy / workspace isolation is out of scope and is deferred to Spec 008.
- The Foundation produces no end-user features; its deliverable is a healthy, demonstrable scaffold ready for Spec 001 (Shell) to build the auth and navigation UX on top of.
