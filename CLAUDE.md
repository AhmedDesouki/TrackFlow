# TrackFlow — Claude Code Instructions

## Project Overview

TrackFlow is a time tracking and project management application designed for freelancers, agency teams, students, and remote workers. It helps users track work hours, manage projects, analyze profitability, and handle invoicing and team attendance.

The frontend is pre-designed and exported from Design OS into `product-plan/`. The backend is built from scratch using **Onion / Clean Architecture** with .NET 9 and SQL Server. Development follows **Specification-Driven Development (SDD)** via spec-kit.

---

## Critical Rules — Read Before Every Task

### 1. Always read the constitution first

Before any `/speckit.specify`, `/speckit.plan`, `/speckit.tasks`, or `/speckit.implement` command, re-read `@memory/constitution.md`. It contains non-negotiable rules.

### 2. Always read the PRD when starting new work

For any new feature or milestone, read `@PRD.md` first.

### 3. UI is locked

The `product-plan/` directory contains the exported Design OS UI. **Never invent new components.** Always use the exported components from `product-plan/shell/` and `product-plan/sections/`. UI changes happen only in dedicated refinement specs.

### 4. Backend architecture is Onion / Clean

Four projects: Domain, Application, Infrastructure, API.

- Dependencies always point **inward** toward the Domain
- Domain depends on **nothing** (no NuGet packages beyond the .NET BCL)
- Application depends only on Domain
- Infrastructure and API depend inward
- Use **LINQ Projections (EF Core)** for entity-to-DTO mapping
- **No AutoMapper. No manual mapping after materialization.**

### 5. SOLID and DI are non-negotiable

- No `new` keyword for services — always inject via constructor
- Register services in dedicated extension methods per layer (`AddApplicationServices`, `AddInfrastructureServices`)
- Small, focused interfaces (Interface Segregation)
- Depend on abstractions, never concretions (Dependency Inversion)

### 6. Rich domain models, not anemic ones

Domain entities own their behavior. Application services orchestrate. Use value objects for concepts like `Money`, `TimeRange`, `EmailAddress`.

### 7. Data shapes are contracts

The TypeScript interfaces in `@product-plan/data-shapes/` and each section's `types.ts` define what the UI expects. Backend DTOs **must match these shapes exactly** (camelCase JSON via the default serializer).

### 8. Ask questions before implementing

For every spec, plan, or implementation, end your initial response with:

> "What questions do you have?"

Wait for answers before proceeding. Never assume.

### 9. One task = one commit

Format: `[T###] short description`
Example: `[T012] add ITimeEntryRepository to Domain layer`

### 10. Stay in your milestone

Implement milestones in order per `@ROADMAP.md`. Do not jump ahead. Do not implement future-phase features (React Native, desktop apps, browser extensions, GPS, idle detection, sync engine, advanced analytics) until their dedicated spec is reached.

### 11. Tests follow the layers

- Domain: pure unit tests, no mocks needed
- Application: unit tests with mocked repository/service interfaces
- API: integration tests against a real SQL Server database using `WebApplicationFactory` (no mocked persistence)
- Frontend: tests based on `tests.md` per section

### 12. Each spec ends with a working demo

If the feature can't be demonstrated end-to-end at the close of `/speckit.implement`, the spec is not finished. Do not merge.

---

## Key Files

- `@PRD.md` — Product requirements and Phase 1 scope
- `@memory/constitution.md` — Architectural principles (non-negotiable)
- `@ROADMAP.md` — Phase plan and spec sequence
- `@product-plan/` — Design OS UI handoff (read-only)
- `@product-plan/product-overview.md` — Product vision from Design OS
- `@product-plan/README.md` — Export package structure
- `@product-plan/data-shapes/overview.ts` — TypeScript contracts the backend DTOs must match

---

## Backend Stack Reminders

- **Runtime:** .NET 9, ASP.NET Core Web API
- **Database:** SQL Server with Entity Framework Core
- **Mapping:** LINQ Projections (EF Core) — no AutoMapper
- **Auth:** ASP.NET Core Identity + JWT
- **Validation:** FluentValidation
- **Logging:** Serilog
- **Testing:** xUnit + Moq + FluentAssertions

## Frontend Stack Reminders

- React 18+, TypeScript
- Tailwind CSS v4
- lucide-react (icons)
- Fonts: Space Grotesk, Inter, JetBrains Mono
- Components are pre-built in `product-plan/`

---

---

## Spec-Kit Workflow

Every feature follows this cycle in order. Never skip a step.

1. `/speckit.specify` — generate the spec from PRD + constitution + product-plan inputs
2. Review the spec, request changes if needed
3. `/speckit.plan` — generate the implementation plan with Constitution Check gates
4. Review the plan, especially the Complexity Tracking table for any documented exceptions
5. `/speckit.tasks` — generate the task list
6. Review the tasks
7. `/speckit.implement` — Claude works task by task, one commit per task
8. Run tests and manual QA
9. Merge to main, tag if a phase milestone completes

---

## Future-Phase Awareness (DO NOT BUILD)

These features influence architecture but are not implemented in Phase 1:

- React Native mobile apps (iOS, Android) sharing types and API contracts
- Desktop apps (Windows, Mac, Linux) — Electron or .NET MAUI
- Browser extensions (Chrome, Firefox, Edge)
- Idle detection, GPS tracking for field workers
- Full multi-device data sync (SQLite + sync engine)
- Advanced analytics and third-party integrations
- Multi-tenancy / workspaces
- Enterprise auth (2FA, refresh tokens, audit log)

Every architectural decision should keep these possible:

- API-first: all business logic behind the API, nothing client-side
- Stateless API (JWT, no server sessions)
- DTO shapes consumable by React Native without modification
- Database schema designed for multi-device sync (GUID IDs, `UpdatedAt` timestamps, soft-delete via `IsDeleted` flag)
- Avoid web-only assumptions in business logic

<!-- SPECKIT START -->

**Active spec**: `005-dashboard` — Spec 004 — Dashboard (Phase 1).

For technologies, project structure, conventions, and shell commands relevant to the
currently active spec, read in order:

1. `specs/005-dashboard/plan.md` — Technical Context, Constitution Check, Onion + frontend layout, complexity tracking for the new `TimerEvent` entity and the `DashboardErrorState` component
2. `specs/005-dashboard/research.md` — R-001/R-002 distinct dashboard DTO shapes (ActiveTimer + Budget), R-003 `LocalCalendar` pure helper, R-004 single-snapshot running-timer contribution, R-005 shared `ProjectHealthExpression`, R-006 `TimerEvent` journal, R-016 tz resolution chain, R-018 polling isolation from Spec 002's `useActiveTimer`, R-019 cross-spec TanStack Query invalidation graph extension
3. `specs/005-dashboard/data-model.md` — extended `UserPreferences.DailyHoursGoal`; new `TimerEvent` entity + `TimerEventKind` enum; EF Core schema (single migration `20260521_AddDailyHoursGoalAndTimerEvents`); five LINQ projection points for `ActiveTimer / DaySummary / WeekSummary / ActiveProjects / ActivityFeed`
4. `specs/005-dashboard/contracts/` — `dashboard.yaml` (the single new aggregate read endpoint), `user-preferences-extension.md` (additive `dailyHoursGoal` field on the existing UserPreferences row)
5. `specs/005-dashboard/quickstart.md` — migration command, the 12-step end-of-spec demo (empty state → start/stop timer → goal indicator → synthetic project-status event → deferred Spec 005 actions → polling behavior → full-page error+retry), troubleshooting matrix

Spec 003 — Projects and Clients (`specs/004-projects-and-clients/`) ships the
`Client` / `Project` / `ProjectTask` / `UserPreferences` entities and the
per-project `burnPercent` / `daysUntilDeadline` projection this spec reuses via the
shared `ProjectHealthExpression`; do not silently amend its contracts. Spec 002 —
Time Tracker (`specs/003-time-tracker/`) ships the `Timer` / `TimeEntry` entities
the dashboard aggregates; this spec extends `TimerService.Start` / `Stop` to also
append a `TimerEvent` per call but adds no public API change to Spec 002. Spec 001
— Shell (`specs/002-shell/`) ships the `/dashboard` route, the post-login redirect,
and the a11y CI gate this spec extends; Spec 000 — Foundation
(`specs/001-foundation/`) ships the auth surface.

<!-- SPECKIT END -->
