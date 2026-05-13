# Implementation Plan: Spec 000 — Foundation

**Branch**: `001-foundation` | **Date**: 2026-05-13 | **Spec**: [spec.md](./spec.md)
**Input**: Feature specification from `specs/001-foundation/spec.md`

## Summary

Establish the buildable, runnable scaffold for TrackFlow: a four-project .NET 9 backend (Onion / Clean Architecture), EF Core 9 against SQL Server with an initial Identity migration applied via manual command, ASP.NET Core Identity + JWT bearer authentication issuing 8-hour tokens, three xUnit test projects (one per testable layer) with a real-DB integration smoke test, Serilog console logging, FluentValidation in the request pipeline, a Vite-powered React 18 + TypeScript + Tailwind CSS v4 frontend that imports unchanged from `product-plan/`, and `.editorconfig` + analyzer + architecture-rule plumbing that blocks any inward-dependency violation at build time. Every API endpoint is exposed under the `/api/v1/...` prefix. No end-user features are delivered; the deliverable is a demonstrable scaffold ready for Spec 001 — Shell.

## Technical Context

**Language/Version**: C# 13 on .NET 9 (backend); TypeScript 5.x on Node.js 22 LTS (frontend)
**Primary Dependencies**: ASP.NET Core 9 Web API; EF Core 9 + Microsoft.EntityFrameworkCore.SqlServer; ASP.NET Core Identity (Microsoft.AspNetCore.Identity.EntityFrameworkCore); Microsoft.AspNetCore.Authentication.JwtBearer; Serilog.AspNetCore + Serilog.Sinks.Console; FluentValidation.AspNetCore; xUnit + Moq + FluentAssertions; NetArchTest.Rules for architecture-rule enforcement. Frontend: React 18, TypeScript, Tailwind CSS v4, lucide-react, Vite as build tool.
**Storage**: SQL Server (LocalDB acceptable for local dev; SQL Server container or remote instance for everything else). Schema created exclusively via EF Core migrations applied with `dotnet ef database update`.
**Testing**: xUnit per Constitution Principle VI — Domain.Tests are pure unit tests (zero mocks); Application.Tests are mocked unit tests with Moq; API.Tests are integration tests using `WebApplicationFactory<Program>` against a real SQL Server database (no mocked persistence). FluentAssertions across all three.
**Target Platform**: Web — Linux server for production (eventual), Windows for current dev environment. Backend and frontend are independently runnable.
**Project Type**: Web application — backend (.NET) + frontend (React via Vite) in a single repository (monorepo).
**Performance Goals**: SC-001: clone → `/api/v1/health` 200 in under 15 minutes for a new developer. SC-006: frontend dev server cold start in under 60 seconds. SC-007: `/api/v1/health` reports DB failure in a structured payload within 2 seconds.
**Constraints**: No AutoMapper or third-party object mappers (Constitution IV). No `new` for services (Constitution III). No auto-migration at API startup (clarification Q1). CORS allow-list from configuration only, no permissive defaults (clarification Q2, FR-024). 8-hour JWT lifetime, no refresh tokens (clarification Q3, FR-025). Password min length 10, digit + lowercase required only (clarification Q4, FR-026). Every endpoint under `/api/v1/...` (clarification Q5, FR-027). Inward-only project references enforced at build time (FR-022).
**Scale/Scope**: Foundation has no end users. Audience is the TrackFlow development team. ~7 projects total (4 prod + 3 tests) + 1 frontend package. Three protected endpoints surfaced (`/api/v1/health`, `/api/v1/auth/register`, `/api/v1/auth/login`, `/api/v1/whoami`).

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle | Check | Status |
|---|---|---|
| I. Onion / Clean Architecture | Does this feature require a new project? If yes, justify in Complexity Tracking. | ✅ Pass — exactly four production projects (Domain, Application, Infrastructure, API) plus three test projects, matching the constitutional layout. No additional projects. |
| II. Rich Domain Models | Are domain behaviors in the entity, not the service? Are value objects used for rich concepts? | ✅ Pass — Foundation introduces no domain entities beyond the Identity-managed `ApplicationUser`. A `Timestamps` value object (carrying `CreatedAt`/`UpdatedAt` UTC + `IsDeleted`) is defined in Domain to enforce the contract for every future entity. |
| III. SOLID + DI | No `new` for services. Per-layer extension methods register all dependencies. | ✅ Pass — `AddApplicationServices`, `AddInfrastructureServices`, `AddPresentationServices` extension methods are the only registration surface, called once from the API composition root. |
| IV. LINQ Projections | Mapping done at query level? No AutoMapper? No post-materialization mapping? | ✅ Pass — `/api/v1/whoami` reads the current user identity directly from `ClaimsPrincipal` (no projection needed). The `WhoAmI` and `AuthResponse` DTOs are constructed inline; no mapping library is referenced. |
| V. Data Shapes as Contracts | Does the DTO exactly match `product-plan/data-shapes/` or the section's `types.ts`? | ✅ Pass — `product-plan/` does not yet specify auth or health DTOs (these are Foundation-only). Foundation DTOs use camelCase JSON via the default `System.Text.Json` serializer to stay forward-compatible with `product-plan/types.ts` once Shell starts wiring sections. |
| VI. Test Discipline | Domain = unit (no mocks), Application = mocked unit, API = integration (real DB). | ✅ Pass — Domain.Tests asserts a `Timestamps` invariant with no mocks; Application.Tests asserts a service behavior with a mocked `IClock`; API.Tests boots `WebApplicationFactory<Program>` against a real SQL Server and asserts `/api/v1/health` returns 200 with healthy DB status. |
| VII. UI Locked | No new components invented. Sourcing only from `product-plan/shell/` and `product-plan/sections/`. | ✅ Pass — Foundation renders a placeholder page importing from `product-plan/shell/components/index.ts` to prove the import path works without modifying `product-plan/`. No new components are authored. |
| VIII. API-First | GUID IDs, `UpdatedAt`, `IsDeleted` present? No client-side business logic? JWT stateless? | ✅ Pass — `ApplicationUser` uses a GUID primary key (Identity is configured with `IdentityUser<Guid>`). `Timestamps` value object provides the `UpdatedAt` UTC + `IsDeleted` contract. JWT is fully stateless (no server session). Every endpoint is under `/api/v1/...`. |

**Verdict**: All gates pass with zero violations. No Complexity Tracking entries needed.

## Project Structure

### Documentation (this feature)

```text
specs/001-foundation/
├── plan.md                  # This file (/speckit-plan output)
├── spec.md                  # Feature specification
├── research.md              # Phase 0 output (this run)
├── data-model.md            # Phase 1 output (this run)
├── quickstart.md            # Phase 1 output (this run)
├── contracts/               # Phase 1 output (this run)
│   ├── health.yaml
│   ├── auth.yaml
│   └── whoami.yaml
├── checklists/
│   └── requirements.md      # Created by /speckit-specify
└── tasks.md                 # Phase 2 output (created by /speckit-tasks, NOT here)
```

### Source Code (repository root)

```text
TrackFlow/                                # repo root (monorepo)
├── TrackFlow.sln                         # Solution file referencing every .csproj
├── Directory.Build.props                 # Common MSBuild settings (TargetFramework, Nullable, TreatWarningsAsErrors)
├── .editorconfig                         # Style + analyzer rules (FR-021)
│
├── src/                                  # Production projects (Onion layers, inward references)
│   ├── TrackFlow.Domain/
│   │   ├── ValueObjects/
│   │   │   └── Timestamps.cs             # UTC UpdatedAt + IsDeleted contract
│   │   ├── Common/
│   │   │   └── IClock.cs                 # Abstraction for time (testable)
│   │   └── TrackFlow.Domain.csproj       # No NuGet beyond BCL (Constitution I)
│   │
│   ├── TrackFlow.Application/
│   │   ├── Auth/
│   │   │   ├── Dtos/
│   │   │   │   ├── RegisterRequest.cs
│   │   │   │   ├── LoginRequest.cs
│   │   │   │   └── AuthResponse.cs
│   │   │   ├── Services/
│   │   │   │   ├── IAuthService.cs
│   │   │   │   └── AuthService.cs
│   │   │   └── Validators/
│   │   │       ├── RegisterRequestValidator.cs
│   │   │       └── LoginRequestValidator.cs
│   │   ├── Extensions/
│   │   │   └── ApplicationServiceCollectionExtensions.cs   # AddApplicationServices
│   │   └── TrackFlow.Application.csproj  # References Domain only
│   │
│   ├── TrackFlow.Infrastructure/
│   │   ├── Persistence/
│   │   │   ├── TrackFlowDbContext.cs     # IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
│   │   │   ├── ApplicationUser.cs        # IdentityUser<Guid>
│   │   │   └── Migrations/
│   │   │       └── 00000000000000_InitialIdentitySchema.cs
│   │   ├── Auth/
│   │   │   ├── JwtTokenService.cs        # IAuthService delegate for token issuance
│   │   │   └── JwtOptions.cs
│   │   ├── Time/
│   │   │   └── SystemClock.cs            # IClock implementation
│   │   ├── Extensions/
│   │   │   └── InfrastructureServiceCollectionExtensions.cs   # AddInfrastructureServices
│   │   └── TrackFlow.Infrastructure.csproj # References Application + Domain
│   │
│   └── TrackFlow.API/
│       ├── Controllers/
│       │   ├── HealthController.cs       # GET /api/v1/health
│       │   ├── AuthController.cs         # POST /api/v1/auth/register, /login
│       │   └── WhoAmIController.cs       # GET /api/v1/whoami (protected)
│       ├── Extensions/
│       │   ├── PresentationServiceCollectionExtensions.cs   # AddPresentationServices (CORS, Swagger, controllers)
│       │   └── SerilogConfiguration.cs
│       ├── Properties/
│       │   └── launchSettings.json
│       ├── Program.cs                    # Composition root only — wires Add*Services()
│       ├── appsettings.json
│       ├── appsettings.Development.json
│       └── TrackFlow.API.csproj          # References Infrastructure + Application + Domain
│
├── tests/                                # xUnit test projects (one per testable layer)
│   ├── TrackFlow.Domain.Tests/
│   │   ├── ValueObjects/
│   │   │   └── TimestampsTests.cs        # Smoke: invariant on Timestamps (zero mocks)
│   │   └── TrackFlow.Domain.Tests.csproj
│   │
│   ├── TrackFlow.Application.Tests/
│   │   ├── Auth/
│   │   │   └── AuthServiceTests.cs       # Smoke: AuthService with mocked IUserManagerAdapter (Moq)
│   │   └── TrackFlow.Application.Tests.csproj
│   │
│   └── TrackFlow.API.Tests/
│       ├── Health/
│       │   └── HealthEndpointTests.cs    # Smoke: WebApplicationFactory → /api/v1/health → 200
│       ├── Architecture/
│       │   └── DependencyRuleTests.cs    # NetArchTest: Domain forbids referencing other projects
│       ├── TrackFlowApiFactory.cs        # WebApplicationFactory<Program> with test SQL Server
│       └── TrackFlow.API.Tests.csproj
│
├── frontend/                             # React 18 + TS + Tailwind v4 (Vite)
│   ├── package.json
│   ├── vite.config.ts
│   ├── tsconfig.json
│   ├── tailwind.config.ts                # Imports tokens from product-plan/design-system
│   ├── postcss.config.cjs
│   ├── index.html
│   └── src/
│       ├── main.tsx
│       ├── App.tsx                       # Placeholder page that imports from product-plan/shell
│       └── styles/
│           └── tokens.css                # Re-exports product-plan/design-system/tokens.css
│
├── product-plan/                         # Design OS export — READ-ONLY (Constitution VII)
│
└── specs/                                # Spec-kit feature specs (already exists)
```

**Structure Decision**: Monorepo with backend Onion layout under `src/` and `tests/`, frontend isolated under `frontend/`. This matches Constitution Principle I (four-project Onion layout, dependencies pointing inward), keeps the frontend dependency-independent of the backend build, and leaves `product-plan/` untouched (Constitution VII). The single `TrackFlow.sln` references every `.csproj`; the frontend has its own `package.json` and Vite config and is not part of the .NET solution.

## Complexity Tracking

> Fill ONLY if Constitution Check has violations that must be justified.

No violations. Constitution Check passed cleanly on the first evaluation and again after Phase 1 design (see end of plan).

## Post-Design Re-evaluation

After Phase 1 (data-model.md + contracts/ + quickstart.md) was generated, the Constitution Check above was re-evaluated:

- Principle II remains compliant: the introduction of `Timestamps` as a value object in Domain reinforces the principle rather than violating it.
- Principle V remains compliant: the contracts under `contracts/` use camelCase JSON throughout (`accessToken`, `expiresAt`, `userId`, `status`, `database.connected`), keeping forward compatibility with `product-plan/types.ts` shapes.
- Principle VIII remains compliant: every contract path begins with `/api/v1/`, every persisted column inherits `Id (Guid)`, `UpdatedAt (UTC)`, `IsDeleted (bool)`.

No new violations were introduced during design. Plan is ready for `/speckit-tasks`.
