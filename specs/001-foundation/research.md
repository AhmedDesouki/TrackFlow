# Phase 0 Research: Spec 000 — Foundation

**Spec**: [spec.md](./spec.md) · **Plan**: [plan.md](./plan.md) · **Date**: 2026-05-13

The spec and constitution lock the broad stack (.NET 9, EF Core + SQL Server, Identity + JWT, Serilog, FluentValidation, xUnit + Moq + FluentAssertions, React 18 + TS + Tailwind v4). This research resolves the remaining narrow choices that are not in the constitution: which packages, which patterns, which conventions.

No `NEEDS CLARIFICATION` markers remain in the spec. Every research item below was a "we know the technology but not the precise approach" question.

---

## R-001: EF Core + SQL Server provider package

- **Decision**: `Microsoft.EntityFrameworkCore.SqlServer` (the official provider) referenced from `TrackFlow.Infrastructure` only.
- **Rationale**: It is the canonical provider, kept in lockstep with EF Core 9 by Microsoft, and supports all features Foundation needs (migrations, async, query splitting). Constitution Principle I forbids Domain from referencing EF Core, so the package is constrained to Infrastructure.
- **Alternatives considered**: `Pomelo.EntityFrameworkCore.MySql` (rejected — SQL Server is the locked database). `Microsoft.Data.SqlClient` directly (rejected — bypasses EF and forces hand-rolled mapping, violating Constitution IV).

## R-002: Migration application strategy (locked by clarification Q1)

- **Decision**: Migrations are applied exclusively via `dotnet ef database update`. `Program.cs` MUST NOT call `db.Database.Migrate()` or `db.Database.EnsureCreated()`.
- **Rationale**: The spec clarification (Q1, 2026-05-13) explicitly chose manual migration to keep dev behavior production-shaped and to prevent silent schema mutation on startup. An attempt to query an un-migrated database surfaces as a clear SQL error identifying the missing tables.
- **Alternatives considered**: Auto-migrate on startup (rejected per clarification). Conditional auto-migrate in `Development` only (rejected — leaks behavior divergence between environments).

## R-003: JWT bearer configuration approach

- **Decision**: Configure `JwtBearerOptions` via the options pattern (`builder.Services.AddOptions<JwtOptions>().Bind(...).ValidateOnStart()`). The signing key, issuer, audience, and `AccessTokenLifetimeHours` are bound from a `Jwt` section of configuration. `ValidateOnStart()` causes the API to fail immediately if any field is missing — satisfying FR-013 and the "fail-fast" edge case.
- **Rationale**: `ValidateOnStart()` plus `[Required]` data annotations on `JwtOptions` produces a clear `OptionsValidationException` at boot rather than a quiet token-signing failure during the first request. The options pattern keeps the secret out of any class field, only resolvable via DI.
- **Alternatives considered**: Reading the secret directly from `IConfiguration` inside a token service (rejected — bypasses validation and leaks config-string typos to runtime). Hard-coded fallback for dev (rejected — explicitly forbidden by the "Missing JWT secret" edge case in spec).

## R-004: JWT token lifetime and refresh (locked by clarification Q3)

- **Decision**: 8 hours, configurable via `Jwt:AccessTokenLifetimeHours` (default `8`). No refresh-token endpoint in Foundation.
- **Rationale**: Direct lock-in from spec clarification Q3, recorded in FR-025. Eight hours covers one working session without a refresh mechanism. Spec 007 will introduce refresh-token rotation and at that point this value will be reduced to 15–60 minutes via the same configuration key (zero-code change).
- **Alternatives considered**: 1 hour (rejected — would lock users out hourly with no refresh). 24 hours (rejected — too generous for a system with no revocation list).

## R-005: Password policy (locked by clarification Q4)

- **Decision**: Configure ASP.NET Identity options as:
  - `RequiredLength = 10`
  - `RequireDigit = true`
  - `RequireLowercase = true`
  - `RequireUppercase = false`
  - `RequireNonAlphanumeric = false`
  - `RequiredUniqueChars = 1` (default)
- **Rationale**: Direct lock-in from spec clarification Q4, recorded in FR-026. Aligns with NIST 800-63B: prioritize length over composition. Breached-password screening is deferred to Spec 007.
- **Alternatives considered**: Identity defaults (rejected — length 6 is below NIST floor). Length 12 + all classes (rejected — user friction outweighs the marginal entropy gain).

## R-006: CORS configuration (locked by clarification Q2)

- **Decision**: Read a `Cors:AllowedOrigins` array from configuration; register a single named policy that uses exactly those origins, allows credentials, and permits the `Authorization` header. `ValidateOnStart()` on the bound options ensures a missing or empty array fails the API at boot.
- **Rationale**: Direct lock-in from spec clarification Q2, recorded in FR-024. A single discipline applied in every environment prevents the "works in Development, fails in Production" CORS class of bugs. React Native and a desktop client will, in later phases, add their respective origins (`exp://`, `tauri://`, etc.) to the same allow-list.
- **Alternatives considered**: `AllowAnyOrigin()` in Development (rejected per clarification). Header-based CORS (not applicable — CORS *is* HTTP-header-based; this was a non-question).

## R-007: API versioning convention (locked by clarification Q5)

- **Decision**: Hard-code the URL prefix `api/v1` at the route-template level on every controller (`[Route("api/v1/[controller]")]` or explicit per-action routes). No `Microsoft.AspNetCore.Mvc.Versioning` package in Foundation.
- **Rationale**: Locked by clarification Q5 / FR-027. The package adds value when multiple versions coexist; Foundation has exactly one version, so the prefix is enough. Adopting the package can happen at the first breaking change without altering existing routes.
- **Alternatives considered**: Header-based versioning (rejected per clarification). Adopting `Asp.Versioning.Mvc` now (rejected — premature; nothing to version against).

## R-008: Architecture-rule enforcement at build/test time

- **Decision**: `NetArchTest.Rules` invoked from `TrackFlow.API.Tests/Architecture/DependencyRuleTests.cs` to assert: (1) Domain has no project dependencies on any other TrackFlow assembly; (2) Application depends only on Domain; (3) Infrastructure does not depend on API. Tests run as part of every `dotnet test` execution and fail the build via the test exit code.
- **Rationale**: Project references alone are insufficient — a developer could add `<ProjectReference>` and only a code reviewer would catch it. NetArchTest runs against the compiled assemblies and surfaces violations as a normal test failure with a clear message. Cheaper than a custom Roslyn analyzer; sufficient for Phase 1.
- **Alternatives considered**: Custom Roslyn analyzer (rejected — significantly more setup for the same outcome). Manual code review (rejected — explicitly disallowed by FR-022 / SC-005, which require build-time blocking).

## R-009: Test infrastructure — real SQL Server for API.Tests

- **Decision**: `WebApplicationFactory<Program>` overrides the `TrackFlowDbContext` connection string to point at a per-run database on the same SQL Server instance the developer uses for development (configurable via `TRACKFLOW_TEST_CONNECTION` environment variable; default falls back to LocalDB with a `_test` suffix). The factory applies migrations at the start of the test fixture and drops the database at the end (xUnit `IAsyncLifetime`).
- **Rationale**: Constitution Principle VI explicitly bans mocked persistence at the API layer. A real database catches real EF Core query and migration behavior. LocalDB is appropriate for Foundation; Spec 010 (Deployment) may swap in Testcontainers for SQL Server in CI.
- **Alternatives considered**: EF Core InMemory provider (rejected — does not support SQL Server features like row versions, sequences, or precise migration shape). SQLite InMemory (rejected — dialect mismatch). Testcontainers (deferred to Spec 010 — adds Docker dependency that Foundation should not require).

## R-010: Frontend toolchain — Vite

- **Decision**: Vite 5+ as the React + TypeScript scaffold tool, configured with the official `@vitejs/plugin-react` and Tailwind CSS v4 via `@tailwindcss/vite`.
- **Rationale**: Vite is the de-facto modern toolchain for React + TS and has first-party Tailwind v4 integration. It supports the Design OS export's file structure unchanged (TSX components import directly). Create-React-App is unmaintained as of 2023.
- **Alternatives considered**: Next.js (rejected — overkill for Phase 1 single-page app; SSR not needed). Webpack from scratch (rejected — no value over Vite). Parcel (rejected — less mature React + TS + Tailwind v4 story).

## R-011: Design OS token integration

- **Decision**: The frontend `tailwind.config.ts` extends from `product-plan/design-system/` token mappings, and `frontend/src/styles/tokens.css` re-exports `product-plan/design-system/tokens.css` via `@import`. The three Google Fonts (Space Grotesk, Inter, JetBrains Mono) are loaded via `index.html` `<link>` tags as documented in `product-plan/design-system/fonts.md`. No file inside `product-plan/` is modified (Constitution VII).
- **Rationale**: Keeps `product-plan/` immutable while wiring its tokens and fonts into the live app. Future Design OS updates will be a single export-replacement step.
- **Alternatives considered**: Copy tokens into the frontend (rejected — duplication, drift risk). Modify `product-plan/` (rejected — Constitution VII).

## R-012: Serilog configuration

- **Decision**: Configure Serilog in `Program.cs` via `UseSerilog((ctx, sp, cfg) => cfg.ReadFrom.Configuration(ctx.Configuration))` so all sink/level configuration is data-driven from `appsettings.json`. Default to `Information` level on `Microsoft.*`, `Warning` on `Microsoft.AspNetCore.HttpResults`, and `Information` on the application namespace, written to console with `Serilog.Sinks.Console`.
- **Rationale**: Configuration-driven Serilog setup means Spec 009 (Observability) can swap in OpenTelemetry sinks, enrichers, and Application Insights without touching `Program.cs`. Foundation only needs console output.
- **Alternatives considered**: Code-only Serilog config (rejected — locks behavior into the binary). `Microsoft.Extensions.Logging` defaults (rejected — Constitution requires Serilog).

## R-013: FluentValidation wiring

- **Decision**: Use `FluentValidation.DependencyInjectionExtensions` to register validators via assembly scan from the Application layer (`AddValidatorsFromAssembly(typeof(RegisterRequestValidator).Assembly)`). Use `SharpGrip.FluentValidation.AutoValidation.Mvc` (or the lightweight built-in approach: invoking the registered validator in the AuthService) for request validation. **Lean Foundation choice**: invoke validators explicitly inside `AuthService` to avoid pulling in a third-party MVC integration.
- **Rationale**: Explicit invocation inside the service keeps the dependency graph small and makes the validation behavior deterministic and testable in `TrackFlow.Application.Tests`. The MVC auto-validation package can be added later if the controller surface grows.
- **Alternatives considered**: `FluentValidation.AspNetCore` (deprecated/discontinued in favor of the auto-validation packages). Manual validation in controllers (rejected — leaks domain rules into the presentation layer, violating Constitution III).

## R-014: `.editorconfig` and analyzer policy

- **Decision**: Single `.editorconfig` at the repo root with:
  - `dotnet_diagnostic.CA*` warnings elevated to errors for high-impact rules (CA1062 null checks, CA2007 ConfigureAwait, CA1305 culture). Style rules (`IDE*`) set to suggestion in tests, warning in production code.
  - `TreatWarningsAsErrors=true` in `Directory.Build.props` for production projects; `false` for test projects (Moq and xUnit attributes produce non-actionable warnings).
  - `Nullable=enable`, `ImplicitUsings=enable` across the board.
  - The analyzers come from the .NET SDK's built-in `Microsoft.CodeAnalysis.NetAnalyzers`; no additional analyzer NuGets in Foundation.
- **Rationale**: Built-in analyzers cover the highest-impact SOLID/null-safety violations without external dependencies. `StyleCop.Analyzers` and `SonarAnalyzer.CSharp` are valuable but add review noise that Foundation does not need.
- **Alternatives considered**: StyleCop + SonarAnalyzer + Roslynator (rejected — too much rule noise at Phase 1; defer to Spec 009/010 if needed). No `TreatWarningsAsErrors` (rejected — undermines the "clean build" success criterion SC-002).

---

## Open questions for `/speckit-tasks`

None. The research above fully resolves every choice the spec did not pin down. The tasks generator can proceed.
