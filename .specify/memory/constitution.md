<!--
SYNC IMPACT REPORT
==================
Version change: template (0.0.0) → 1.0.0
All principles are new — first fill of blank template.

Principles added:
  - I.   Onion / Clean Architecture
  - II.  Rich Domain Models
  - III. SOLID and Dependency Injection
  - IV.  LINQ Projections — No AutoMapper
  - V.   Data Shapes Are API Contracts
  - VI.  Test Discipline by Layer
  - VII. UI Is Locked (Design OS)
  - VIII.API-First and Future-Compatibility

Sections added:
  - Backend Stack Constraints
  - Development Workflow

Templates updated:
  - .specify/templates/plan-template.md  ✅ Constitution Check gates filled with TrackFlow-specific checks
  - .specify/templates/tasks-template.md ✅ Path conventions extended with TrackFlow layer paths
  - .specify/templates/spec-template.md  ✅ No changes needed — generic structure is compatible

Deferred TODOs: none
-->

# TrackFlow Constitution

## Core Principles

### I. Onion / Clean Architecture

The solution MUST follow a strict four-layer Onion architecture:

- **TrackFlow.Domain** — entities, value objects, repository interfaces; depends on nothing beyond the .NET BCL
- **TrackFlow.Application** — use cases, DTOs, service interfaces and implementations; depends only on Domain
- **TrackFlow.Infrastructure** — EF Core, SQL Server, external service adapters; implements Application/Domain interfaces
- **TrackFlow.API** — controllers, middleware, DI composition root; depends on all inner layers

Dependencies MUST always point inward. A Domain project reference to any other TrackFlow project is a constitutional
violation. A new project may only be added when its purpose cannot fit any existing layer; the violation MUST be
documented in the Complexity Tracking table of the relevant `plan.md`.

### II. Rich Domain Models

Domain entities MUST own their behavior and enforce their invariants. Anemic models — entities that are mere data
bags with no methods — are forbidden.

- Value objects MUST be used for concepts with semantics beyond a primitive: `Money`, `TimeRange`, `EmailAddress`,
  `BillableRate`
- Entity factories or constructors MUST validate invariants and throw domain exceptions on violation
- Application services orchestrate use cases; they MUST NOT contain domain logic

### III. SOLID and Dependency Injection

- No `new` keyword for services — all service dependencies MUST be injected via constructor
- Services MUST be registered in dedicated extension methods per layer: `AddDomainServices`,
  `AddApplicationServices`, `AddInfrastructureServices`
- Interfaces MUST be small and focused (Interface Segregation); one interface per behavioral contract
- All code MUST depend on abstractions, never on concretions (Dependency Inversion)

### IV. LINQ Projections — No AutoMapper

Entity-to-DTO mapping MUST be done exclusively via LINQ projections at the EF Core query level:

- The `Select(e => new SomeDto { ... })` projection is written once, inside the repository or query handler
- No AutoMapper, no Mapster, no third-party object mappers of any kind
- No manual mapping code after `.ToList()` / `.FirstOrDefaultAsync()` — mapping after materialization is a violation

### V. Data Shapes Are API Contracts

The TypeScript interfaces in `product-plan/data-shapes/` and each section's `types.ts` are the **source of truth**
for API response shapes. Backend DTOs MUST match these shapes exactly:

- Property names MUST be camelCase (default ASP.NET Core JSON serializer behavior — do not override)
- No extra properties and no missing properties relative to the UI contract
- When a UI contract changes, the DTO changes first, then the query projection updates to match

### VI. Test Discipline by Layer

Tests MUST be scoped to what each layer can and should verify:

- **Domain**: pure unit tests, zero mocks — entities and value objects have no external dependencies
- **Application**: unit tests with mocked repository and service interfaces (Moq)
- **API**: integration tests against a real SQL Server database using `WebApplicationFactory`
- **Frontend sections**: tests defined in each section's `tests.md` and implemented per that spec

Mocked database tests at the API layer are forbidden. Mocked persistence masks real query and transaction behavior
and has caused production incidents in the past.

### VII. UI Is Locked (Design OS)

The `product-plan/` directory is a read-only export from Design OS. It MUST NOT be modified.

- Components MUST be sourced exclusively from `product-plan/shell/` and `product-plan/sections/`
- No new UI components may be invented outside of a dedicated UI refinement spec
- The font stack (Space Grotesk, Inter, JetBrains Mono) and color tokens (violet, amber, slate) MUST be used
  as exported
- Wiring exported components to real API data is the only permitted change during backend-focused milestones

### VIII. API-First and Future-Compatibility

All business logic lives behind the API. Nothing is computed client-side that could be computed server-side.

- The API MUST be stateless: JWT authentication only, no server sessions
- Every entity MUST use GUID primary keys, carry an `UpdatedAt` timestamp, and support soft-delete via `IsDeleted`
- DTO shapes MUST be consumable by React Native without modification — no web-only types or conventions
- Future phases (mobile apps, desktop clients, browser extensions, GPS tracking, multi-device sync engine,
  advanced analytics, multi-tenancy) MUST NOT be built in Phase 1, but every schema and API decision MUST keep
  them possible

## Backend Stack Constraints

The backend stack is fixed for Phase 1 and MUST NOT be substituted:

| Concern | Technology |
|---|---|
| Runtime | .NET 9, ASP.NET Core Web API |
| Database | SQL Server with Entity Framework Core |
| Mapping | LINQ Projections (EF Core only) |
| Auth | ASP.NET Core Identity + JWT |
| Validation | FluentValidation |
| Logging | Serilog |
| Testing | xUnit + Moq + FluentAssertions |

Frontend stack (fixed by Design OS export): React 18+, TypeScript, Tailwind CSS v4, lucide-react.

## Development Workflow

- **Milestone order**: Implement milestones in the sequence defined in `ROADMAP.md`. Do not skip ahead or implement
  features from a future milestone.
- **One task = one commit**: Format `[T###] short description`. Each commit maps to exactly one task in `tasks.md`.
- **Spec before code**: Every feature follows `/speckit-specify` → `/speckit-plan` → `/speckit-tasks` →
  `/speckit-implement`. No ad-hoc implementation.
- **Each spec ends with a demo**: If the feature cannot be demonstrated end-to-end at the close of
  `/speckit-implement`, the spec is not done. Do not merge.
- **Ask before assuming**: After every spec, plan, or implementation response, ask "What questions do you have?"
  and wait for answers before proceeding.

## Governance

This constitution supersedes all other practices, preferences, and prior decisions for the TrackFlow project.
Any proposed amendment MUST:

1. Be documented as a proposed change with rationale
2. Identify every artifact (specs, plans, tasks, templates) the change would affect
3. Include a migration plan for in-progress work
4. Increment the version following semantic versioning:
   - **MAJOR**: backward-incompatible removal or redefinition of a principle
   - **MINOR**: new principle or section added or materially expanded
   - **PATCH**: clarification, wording fix, non-semantic refinement

All pull requests and code reviews MUST verify compliance with every principle above. When a principle must be
bent, the exception MUST be documented in the `Complexity Tracking` table of the relevant `plan.md`.

Runtime development guidance lives in `CLAUDE.md`.

**Version**: 1.0.0 | **Ratified**: 2026-05-12 | **Last Amended**: 2026-05-12
