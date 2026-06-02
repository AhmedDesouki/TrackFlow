# Implementation Plan: Spec 002 — Time Tracker

**Branch**: `003-time-tracker` | **Date**: 2026-05-15 | **Spec**: [spec.md](./spec.md)
**Input**: Feature specification from `specs/003-time-tracker/spec.md`

## Summary

Turn the `/time-tracker` placeholder that Spec 001 left in the shell into the live Time Tracker. On the **backend** (Onion / Clean): add a new bounded "Time Tracking" surface to `TrackFlow.Domain` (the rich entities `TimeEntry`, `ActiveTimer`, `Project`, `Task` plus the value objects `TimeRange` and `Money`); extend `TrackFlow.Application` with use-case services (`ITimerService`, `ITimeEntryService`, `IProjectService`, `ITaskService`, `IInsightsQuery`, `IGapsQuery`, `ITimesheetService`) wired by constructor injection through new layer-extension methods; add EF Core configurations, an initial migration, and repositories under `TrackFlow.Infrastructure`; add seven REST controllers under `TrackFlow.API` exposing the endpoints the section's `types.ts` requires; map entities to DTOs **only** via LINQ projections at the query level. On the **frontend**: replace `frontend/src/pages/sections/TimeTrackerStub.tsx` with a real `TimeTrackerPage.tsx` that wires the unchanged `product-plan/sections/time-tracker/` components — `TimeTracker`, `TimerPanel`, `ActivityTimeline`, `TimeEntryRow`, `GapCard`, `InsightsSidebar`, `TimesheetView` — to live data through a small typed client and a query/mutation layer; add one lightweight in-page project-management modal (the Q1-clarified affordance) using locked design tokens. The server is authoritative for elapsed time (Q2 clarification — no auto-stop, no auto-pause); the timesheet cell PATCH executes the Q3-clarified replace-with-single-bucket-entry transaction with a confirmation step for multi-entry replacements. Every entry, timer, project, and task carries GUID PK, `UpdatedAt`, and `IsDeleted`; every query scopes by the authenticated user; every screen extends the Shell's WCAG 2.1 AA CI gate; the locked color tokens and font stack apply to all new UI.

## Technical Context

**Language/Version**: .NET 9 / C# 13 (backend, unchanged from Foundation); TypeScript 5.x on Node.js 22 LTS (frontend). React 19 + Vite, already installed by Shell.
**Primary Dependencies** — backend: existing — ASP.NET Core Web API, EF Core (SQL Server), ASP.NET Core Identity + JWT, FluentValidation, Serilog. **No new NuGet packages introduced.** Frontend: adds **`@tanstack/react-query` v5** (cache + invalidation across the entry / timer / insights / gaps / timesheet / projects endpoints) and **`date-fns` v3** (Mon-start week boundaries, `HH:MM:SS` elapsed formatting, ISO-to-local conversion); reuses Shell's stack — `react-router-dom` v6, Vitest, `@testing-library/react` + `user-event`, `vitest-axe`. No new icon or charting library — the locked components ship with `lucide-react` already.
**Storage**: SQL Server via EF Core. New tables: `TimeEntries`, `ActiveTimers`, `Projects`, `Tasks`, `GapDismissals` (small auxiliary table for FR-018). One new EF Core migration introduces all five tables plus the indexes listed in `data-model.md`. No client-side persistence introduced (the Shell's `trackflow.session.v1` localStorage key is reused unchanged); per FR-035 the client must never hold time entries only in memory.
**Testing** — backend: pure xUnit unit tests on the Domain layer for `TimeEntry`, `ActiveTimer`, `Project`, `Task`, `TimeRange`, `Money` (no mocks, per Constitution VI); xUnit + Moq + FluentAssertions on Application services with mocked repositories; xUnit integration tests on the API surface via `WebApplicationFactory` against a real SQL Server database. **Mocked persistence at the API layer remains forbidden** (Constitution VI). Frontend: Vitest + Testing Library for `TimeTrackerPage`, the project-management modal, the manual-entry form, the inline-edit row, the cell-PATCH confirmation dialog, the live elapsed-time hook, and the `vitest-axe` gate. The frontend tests follow `product-plan/sections/time-tracker/tests.md`.
**Target Platform**: Web — desktop Chromium/Firefox/Safari latest, plus mobile/tablet from 360 px viewport upward (inherited from Shell SC-008). The .NET backend runs on the same Kestrel host that Foundation introduced; no platform change.
**Project Type**: Web application — first vertical-slice feature on top of the Onion backend Spec 000 stood up.
**Performance Goals**: SC-001 (start → stop → see entry on timeline in under 10 s); SC-002 (manual entry in under 30 s); SC-003 (description correction in under 5 s); SC-006 (full state re-hydration on reload); SC-009 (Tracker ↔ Timesheet tab switch in under 1 s); SC-010 (timesheet cell save in under 2 s); SC-008 (insights sidebar live drift < 1 s per minute). Backend endpoints serving the timeline / insights / gaps / timesheet read paths target a server-side p95 latency below ~150 ms on a single-user workload (well within the user-facing SCs and within typical SaaS expectations); a contract test enforces SC-011 (`types.ts` shape equivalence).
**Constraints**: Constitution I — no new .NET projects. Constitution II — domain entities own their invariants (e.g., `TimeRange` enforces `end > start`; `ActiveTimer.Stop(IClock)` rejects zero elapsed). Constitution III — every new service registered through `AddApplicationServices` and `AddInfrastructureServices`; no `new` for services. Constitution IV — entity-to-DTO mapping only via LINQ projections; **no AutoMapper, no post-materialization mapping**. Constitution V — DTOs match `product-plan/sections/time-tracker/types.ts` and `product-plan/data-shapes/overview.ts` exactly. Constitution VII — section components consumed unchanged from `product-plan/sections/time-tracker/`. Constitution VIII — GUIDs, `UpdatedAt`, `IsDeleted` on every new entity; no client-side business logic beyond UI state and the per-second live extrapolation of an already-running timer. Q1 clarification — Spec 002 owns minimal `Project` + `Task` and the lightweight management affordance; Spec 003 extends. Q2 clarification — server-recorded `startedAt` is the single source of truth; no auto-stop. Q3 clarification — timesheet cell PATCH executes replace-with-single-bucket-entry with a confirmation step for multi-entry replacements.
**Scale/Scope**: Single-tenant (no multi-tenancy until Spec 008). One user per session. Expected order-of-magnitude per active user during Phase 1 — entries: ~10 / day, ~3 600 / year; projects: ~10–50; tasks: ~50–250. EF Core composite indexes on `(UserId, StartedAt)` for the timeline / insights / gap queries and `(UserId, StartedAt, IsDeleted)` for the timesheet week-range scan keep all read paths well under the latency budget at this scale. Approximately **22 new backend C# files** across the four layers + 1 EF Core migration; approximately **18 new frontend TypeScript modules** + 7 wired locked components + 1 lightweight management modal; ~6 new OpenAPI files under `contracts/` (one per resource group) + 1 markdown contract for time-zone handling.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle | Check | Status |
|---|---|---|
| I. Onion / Clean Architecture | Does this feature require a new project? If yes, justify in Complexity Tracking. | ✅ Pass — no new projects. All new code fits in the existing `TrackFlow.Domain`, `TrackFlow.Application`, `TrackFlow.Infrastructure`, `TrackFlow.API` projects. Dependencies still point inward; `TrackFlow.Domain` adds no NuGet packages. |
| II. Rich Domain Models | Are domain behaviors in the entity, not the service? Are value objects used for rich concepts? | ✅ Pass — `TimeEntry` owns its end-after-start invariant via the `TimeRange` value object; `ActiveTimer.Stop(IClock)` returns a new `TimeEntry` and rejects zero elapsed (FR-007); `Project.Rename`, `Task.Rename`, `Project.SoftDelete` mutate state through entity methods. `TimeRange` and `Money` are introduced as value objects per FR-038 and re-used in Spec 003. Application services only orchestrate (per Constitution II): they load aggregates, invoke domain methods, persist, and project to DTOs. |
| III. SOLID + DI | No `new` for services. Per-layer extension methods register all dependencies. | ✅ Pass — every new interface (`ITimerService`, `ITimeEntryService`, `IProjectService`, `ITaskService`, `IInsightsQuery`, `IGapsQuery`, `ITimesheetService`, `IClock`, plus the seven new repository interfaces) is registered in `AddApplicationServices` / `AddInfrastructureServices`. Controllers receive their dependencies through constructor injection only. Interfaces are small and single-responsibility (e.g., `IClock` is one method; the query-only services don't expose mutating verbs). |
| IV. LINQ Projections | Mapping done at query level? No AutoMapper? No post-materialization mapping? | ✅ Pass — every new repository / query method returns DTOs through `.Select(e => new SomeDto { … })` projections inside `IQueryable` chains; nothing maps after `.ToListAsync()` / `.FirstOrDefaultAsync()`. No AutoMapper / Mapster / object-mapper added. A contract test (SC-011) verifies DTO shape equality with `types.ts`; the implementation guard is enforced by code review per Constitution IV. |
| V. Data Shapes as Contracts | Does the DTO exactly match `product-plan/data-shapes/` or the section's `types.ts`? | ✅ Pass — every endpoint's response DTO is a 1:1 projection of an interface in `product-plan/sections/time-tracker/types.ts` (`ActiveTimer`, `TimeEntry`, `GapSuggestion`, `ProjectOption`, `TaskOption`, `InsightsSummary`, `TimesheetWeek`, `TimesheetRow`). Property names stay camelCase via the default ASP.NET Core JSON serializer (the Foundation `Program.cs` does not override naming). `ProjectOption.clientName` is populated as `null` until Spec 003 (FR-028). |
| VI. Test Discipline | Domain = unit (no mocks), Application = mocked unit, API = integration (real DB). | ✅ Pass — see Technical Context. Domain entity + value-object tests have no mocks; Application service tests mock only repository interfaces; API tests run against a real SQL Server through `WebApplicationFactory` (no in-memory provider, no mocked DbContext). SC-014 enforces the discipline. |
| VII. UI Locked | No new components invented. Sourcing only from `product-plan/shell/` and `product-plan/sections/`. | ⚠️ **Justified deviation — see Complexity Tracking #1.** All seven Time Tracker section components are imported from `product-plan/sections/time-tracker/` unchanged. One new modal (`ManageProjectsModal`) is introduced for the FR-028a / Q1 clarification — Design OS does not export a project-management UI. The modal uses only locked design tokens (violet/amber/slate) and the locked font stack and is auxiliary content, not a new section component. |
| VIII. API-First | GUID IDs, `UpdatedAt`, `IsDeleted` present? No client-side business logic? JWT stateless? | ✅ Pass — `TimeEntry`, `ActiveTimer`, `Project`, `Task` all carry GUID PKs (`Guid.NewGuid()` at construction), `UpdatedAt` (a `Timestamps` value object reused from Foundation), and `IsDeleted` (default `false`). Soft-delete is uniform. The only client-side computation introduced is per-second extrapolation of an already-running timer's elapsed time and earnings for UX (FR-020), and an active-nav-item derivation reused from Shell — neither is business logic. JWT remains stateless; the server is authoritative for elapsed time (FR-001, FR-006). |

**Verdict**: All gates pass with one documented deviation (Constitution VII — project-management modal). See Complexity Tracking below.

## Project Structure

### Documentation (this feature)

```text
specs/003-time-tracker/
├── plan.md                  # This file (/speckit-plan output)
├── spec.md                  # Feature specification (with Clarifications session)
├── research.md              # Phase 0 output (this run)
├── data-model.md            # Phase 1 output (this run)
├── quickstart.md            # Phase 1 output (this run)
├── contracts/               # Phase 1 output (this run)
│   ├── README.md            # Pointer to Foundation + Shell contracts; index of this spec's contracts
│   ├── time-entries.yaml    # Entry CRUD (timeline read + manual create + inline edit + soft-delete)
│   ├── timer.yaml           # Active timer lifecycle (read / start / stop / update)
│   ├── projects.yaml        # Lightweight Project + Task management (FR-028a)
│   ├── insights.yaml        # Read-only insights summary for "today"
│   ├── gaps.yaml            # Derived gap suggestions + dismissal
│   ├── timesheet.yaml       # Weekly grid read + cell PATCH (replace-with-single-bucket)
│   └── time-zone.md         # How wire-time UTC is converted to the user's local "today" / "this week"
├── checklists/
│   └── requirements.md      # Created by /speckit-specify
└── tasks.md                 # Phase 2 output (created by /speckit-tasks, NOT here)
```

### Source Code (repository root)

```text
TrackFlow/                                  # repo root (monorepo)
├── src/                                    # .NET backend — Onion layout, unchanged at the .sln level
│   ├── TrackFlow.Domain/
│   │   ├── Common/                         # Existing — Timestamps, Entity<T> base
│   │   ├── ValueObjects/                   # NEW files added here
│   │   │   ├── TimeRange.cs                # start + end, invariant end > start
│   │   │   └── Money.cs                    # amount + ISO 4217 currency
│   │   ├── TimeTracking/                   # NEW folder
│   │   │   ├── TimeEntry.cs                # Rich entity; constructor enforces invariants
│   │   │   ├── ActiveTimer.cs              # Rich entity; .Stop(IClock) → TimeEntry
│   │   │   └── GapDismissal.cs             # Tiny auxiliary record (per-user, per-gap-key, per-local-day)
│   │   ├── Projects/                       # NEW folder
│   │   │   ├── Project.cs                  # name + color + defaultHourlyRate?
│   │   │   └── ProjectTask.cs              # name + isBillable, parent ProjectId  (NOTE: class name disambiguates from System.Threading.Tasks.Task)
│   │   └── Abstractions/                   # NEW folder
│   │       ├── IClock.cs                   # Server-time abstraction (testable)
│   │       ├── ITimeEntryRepository.cs
│   │       ├── IActiveTimerRepository.cs
│   │       ├── IProjectRepository.cs
│   │       ├── IProjectTaskRepository.cs
│   │       └── IGapDismissalRepository.cs
│   │
│   ├── TrackFlow.Application/
│   │   ├── Extensions/
│   │   │   └── ServiceCollectionExtensions.cs  # EXTEND — add new service registrations
│   │   ├── TimeTracking/                   # NEW folder
│   │   │   ├── DTOs/                       # 1:1 with types.ts (camelCase, projected via LINQ)
│   │   │   │   ├── TimeEntryDto.cs
│   │   │   │   ├── ActiveTimerDto.cs
│   │   │   │   ├── ProjectOptionDto.cs (+ TaskOptionDto)
│   │   │   │   ├── InsightsSummaryDto.cs
│   │   │   │   ├── GapSuggestionDto.cs
│   │   │   │   └── TimesheetWeekDto.cs (+ TimesheetRowDto)
│   │   │   ├── ITimerService.cs            # Start / Stop / Update / Read
│   │   │   ├── TimerService.cs
│   │   │   ├── ITimeEntryService.cs        # Create manual / List today / Edit / Soft-delete
│   │   │   ├── TimeEntryService.cs
│   │   │   ├── IInsightsQuery.cs           # ReadToday(userId, timeZoneId)
│   │   │   ├── InsightsQuery.cs
│   │   │   ├── IGapsQuery.cs               # ReadToday(...) + Dismiss(gapKey)
│   │   │   ├── GapsQuery.cs
│   │   │   ├── ITimesheetService.cs        # ReadWeek(...) + UpdateCell(...) — implements the Q3 transaction
│   │   │   ├── TimesheetService.cs
│   │   │   ├── Overlap/                    # Pure overlap detection (FR-011)
│   │   │   │   └── EntryOverlapDetector.cs
│   │   │   └── Validators/                 # FluentValidation rules for request DTOs
│   │   │       ├── CreateTimeEntryValidator.cs
│   │   │       ├── UpdateTimeEntryValidator.cs
│   │   │       ├── UpdateTimerValidator.cs
│   │   │       └── UpdateTimesheetCellValidator.cs
│   │   └── Projects/                       # NEW folder — Q1-clarified minimal CRUD
│   │       ├── IProjectService.cs          # Create / Rename / SetDefaultRate / SoftDelete + List
│   │       ├── ProjectService.cs
│   │       ├── IProjectTaskService.cs      # Create / Rename / SetBillable / SoftDelete
│   │       └── ProjectTaskService.cs
│   │
│   ├── TrackFlow.Infrastructure/
│   │   ├── Extensions/
│   │   │   └── ServiceCollectionExtensions.cs  # EXTEND — register the new repositories + reuse SystemClock
│   │   ├── Persistence/
│   │   │   ├── ApplicationDbContext.cs     # EXTEND — DbSet<TimeEntry>, DbSet<ActiveTimer>, DbSet<Project>, DbSet<ProjectTask>, DbSet<GapDismissal>
│   │   │   ├── Configurations/             # NEW EF Core configurations per entity
│   │   │   │   ├── TimeEntryConfiguration.cs
│   │   │   │   ├── ActiveTimerConfiguration.cs
│   │   │   │   ├── ProjectConfiguration.cs
│   │   │   │   ├── ProjectTaskConfiguration.cs
│   │   │   │   └── GapDismissalConfiguration.cs
│   │   │   └── Migrations/
│   │   │       └── 20260515_AddTimeTracking.cs  # Single migration adds all 5 tables + indexes
│   │   ├── Time/                           # EXISTING folder from Foundation (holds SystemClock)
│   │   ├── TimeTracking/                   # NEW folder
│   │   │   ├── TimeEntryRepository.cs      # LINQ projections only
│   │   │   ├── ActiveTimerRepository.cs
│   │   │   ├── GapDismissalRepository.cs
│   │   │   └── Queries/                    # Read-only aggregations
│   │   │       ├── InsightsTodayQuery.cs
│   │   │       ├── GapsTodayQuery.cs
│   │   │       └── TimesheetWeekQuery.cs
│   │   └── Projects/                       # NEW folder
│   │       ├── ProjectRepository.cs
│   │       └── ProjectTaskRepository.cs
│   │
│   └── TrackFlow.API/
│       ├── Controllers/
│       │   ├── TimeEntriesController.cs    # NEW — GET (today) / POST / PATCH / DELETE
│       │   ├── TimerController.cs          # NEW — GET / POST start / POST stop / PATCH
│       │   ├── ProjectsController.cs       # NEW — GET / POST / PATCH / DELETE
│       │   ├── ProjectTasksController.cs   # NEW — POST under /projects/{id}/tasks; PATCH / DELETE on /tasks/{id}
│       │   ├── InsightsController.cs       # NEW — GET /insights/today
│       │   ├── GapsController.cs           # NEW — GET /gaps/today; POST /gaps/{key}/dismiss
│       │   └── TimesheetController.cs      # NEW — GET /timesheet?weekStarting=…; PATCH /timesheet/cell
│       ├── Extensions/
│       │   └── ServiceCollectionExtensions.cs  # EXTEND — wire AddApplicationServices + AddInfrastructureServices
│       └── Program.cs                      # No change beyond the extended registration calls already wired
│
├── tests/
│   ├── TrackFlow.Domain.Tests/             # Pure entity + value-object unit tests (no mocks)
│   │   ├── ValueObjects/
│   │   │   ├── TimeRangeTests.cs
│   │   │   └── MoneyTests.cs
│   │   └── TimeTracking/
│   │       ├── TimeEntryTests.cs           # Invariant: end > start; soft-delete sets flag + UpdatedAt
│   │       ├── ActiveTimerTests.cs         # .Stop(clock) — happy path, zero-elapsed rejection, project/task update
│   │       └── ProjectTests.cs / ProjectTaskTests.cs
│   │
│   ├── TrackFlow.Application.Tests/        # xUnit + Moq + FluentAssertions; mocked repos
│   │   ├── TimeTracking/
│   │   │   ├── TimerServiceTests.cs        # Idempotent start, atomic stop, overlap during update
│   │   │   ├── TimeEntryServiceTests.cs    # Manual create with rate snapshot, overlap rejection, soft-delete
│   │   │   ├── InsightsQueryTests.cs       # Aggregation correctness across timezones (mocked clock)
│   │   │   ├── GapsQueryTests.cs           # >15 min threshold, gap dismissal honored
│   │   │   ├── TimesheetServiceTests.cs    # Read-week shape; UpdateCell single-entry vs multi-entry replacement
│   │   │   └── EntryOverlapDetectorTests.cs
│   │   └── Projects/
│   │       ├── ProjectServiceTests.cs
│   │       └── ProjectTaskServiceTests.cs
│   │
│   └── TrackFlow.API.Tests/                # Integration via WebApplicationFactory + real SQL Server
│       └── TimeTracking/
│           ├── TimerEndpointsTests.cs
│           ├── TimeEntryEndpointsTests.cs
│           ├── ProjectsEndpointsTests.cs
│           ├── ProjectTasksEndpointsTests.cs
│           ├── InsightsEndpointTests.cs
│           ├── GapsEndpointTests.cs
│           ├── TimesheetEndpointTests.cs
│           ├── ContractShapeTests.cs       # SC-011 — validates response JSON against types.ts shapes
│           └── AuthScopeTests.cs           # FR-032 — every endpoint 401s without token; per-user data isolation
│
├── frontend/                               # Vite + React + TS + Tailwind v4
│   ├── package.json                        # + @tanstack/react-query, date-fns
│   ├── vite.config.ts                      # No change to vitest block beyond what Shell already configured
│   └── src/
│       ├── main.tsx                        # EXTEND — wrap <AppRouter/> in <QueryClientProvider>
│       │
│       ├── api/
│       │   ├── client.ts                   # EXTEND — typed fetchers for time-tracker endpoints
│       │   └── timeTracker/                # NEW folder
│       │       ├── entries.ts              # listToday / create / update / delete
│       │       ├── timer.ts                # read / start / stop / update
│       │       ├── projects.ts             # list / create / rename / softDelete (+ tasks variants)
│       │       ├── insights.ts             # readToday
│       │       ├── gaps.ts                 # readToday / dismiss
│       │       └── timesheet.ts            # readWeek / updateCell
│       │
│       ├── hooks/                          # NEW folder — TanStack Query hooks
│       │   ├── useActiveTimer.ts           # Reads + per-second elapsed extrapolation
│       │   ├── useTimeline.ts              # listToday
│       │   ├── useInsightsToday.ts
│       │   ├── useGapsToday.ts
│       │   ├── useTimesheetWeek.ts
│       │   ├── useProjects.ts
│       │   └── useTimerMutations.ts        # start / stop / update with invalidation policy
│       │
│       ├── lib/                            # NEW folder
│       │   ├── localDay.ts                 # Computes "today" / "this week starting Mon" in user's TZ
│       │   ├── duration.ts                 # HH:MM:SS formatter (handles > 24h per FR-005 / long-running edge)
│       │   ├── overlap.ts                  # Client-side overlap pre-check before mutation (matches server)
│       │   └── moneyFormat.ts              # USD-only for Phase 1
│       │
│       ├── pages/
│       │   ├── time-tracker/               # NEW folder
│       │   │   ├── TimeTrackerPage.tsx     # Replaces TimeTrackerStub; wires <TimeTracker> to live data
│       │   │   ├── ManageProjectsModal.tsx # Q1 / FR-028a — minimal project + task management modal
│       │   │   └── ConfirmCellReplaceDialog.tsx  # Q3 — disclosed-count confirmation when N ≥ 2
│       │   └── sections/
│       │       └── TimeTrackerStub.tsx     # REMOVED — replaced by the real page in the route table
│       │
│       └── __tests__/                      # Vitest + RTL — extends Shell's setup
│           ├── api/timeTracker/            # Thin contract tests (response shape vs types.ts)
│           ├── hooks/                      # Hook tests with a mocked QueryClient
│           ├── pages/time-tracker/
│           │   ├── TimeTrackerPage.test.tsx
│           │   ├── ManageProjectsModal.test.tsx
│           │   └── ConfirmCellReplaceDialog.test.tsx
│           └── a11y/
│               └── timeTrackerScreens.axe.test.tsx  # Extends Shell's gate to every new screen / dialog
│
└── product-plan/                           # READ-ONLY (Constitution VII) — unchanged
```

**Structure Decision**: Backend changes follow the **Onion layering exactly** — new folders `TimeTracking/` and `Projects/` are added under each of `Domain`, `Application`, and `Infrastructure`, mirroring the bounded contexts the spec introduces; the API surface adds one controller per resource so routing stays explicit and discoverable. New EF Core configurations and the single new migration live under the existing `Persistence/` folder so the migration history remains linear. On the frontend, the locked `TimeTracker` composite ships with its own subcomponents — `TimeTrackerPage` is the only **integration** layer above them and is the only place callbacks are wired; data fetching is concentrated in `api/timeTracker/` and `hooks/` so the page itself stays declarative. Tests mirror the source tree one level deep (the convention Shell set), keeping Vitest's default discovery glob working without configuration changes. The Domain `Task` entity is named `ProjectTask` to avoid the name collision with `System.Threading.Tasks.Task`; the JSON property name remains `task` to honor the `TaskRef` shape in `types.ts`.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|--------------------------------------|
| **#1 — `ManageProjectsModal` is a new UI surface outside `product-plan/`** — surfaces a tension with Constitution Principle VII ("No new UI components may be invented outside of a dedicated UI refinement spec"). | The Q1 clarification places minimal `Project` + `Task` management inside Spec 002 so the Time Tracker is independently demoable (Constitution: "Each spec ends with a demo"). The Design OS export's `sections/time-tracker/` does **not** include a project-management UI — that surface belongs to Spec 003 (`sections/projects-and-clients/`). Without this modal the empty-state branch of the Time Tracker dead-ends. The modal is constrained to (a) locked color tokens (violet/amber/slate), (b) the locked font stack, (c) the locked `lucide-react` icon set, (d) zero edits anywhere under `product-plan/`. It is intentionally minimal and will be obsoleted when Spec 003's full Projects & Clients section ships. | **Alternative A — "no management UI; require Spec 003 first"**: rejected because it creates a Spec 002 → Spec 003 dependency that breaks the one-spec-at-a-time rule. **Alternative B — "ship Time Tracker with seeded demo projects"**: rejected because seeded projects feel fake on a real user's account and create a migration burden when Spec 003 ships. **Alternative C — "type project names as free text"**: rejected because it violates Constitution V (the `ProjectRef` shape in `types.ts` is an object, not a string) and would force a destructive migration in Spec 003. |

## Post-Design Re-evaluation

After Phase 1 artifacts (`research.md`, `data-model.md`, `contracts/`, `quickstart.md`) were generated, the Constitution Check above was re-evaluated.

- **Principle I (Onion)**: No new project was introduced during Phase 1 design. The new folders all live inside the four existing projects.
- **Principle II (Rich domain)**: The data model placed every invariant on the entity: `TimeRange` enforces `end > start` and is constructed-or-fails; `ActiveTimer.Stop(IClock)` returns a `TimeEntry` and rejects zero elapsed (FR-007); `TimeEntry.Edit(...)` re-validates the new `TimeRange` and re-computes `Earnings` from the snapshot rate; `Project.SoftDelete()` and `ProjectTask.SoftDelete()` are entity methods, not service methods.
- **Principle IV (LINQ projections)**: Every contracted DTO maps to a `Select(e => new SomeDto { … })` projection in the corresponding repository / query (`data-model.md §6` lists the exact projection points). The data model contains no example of post-materialization mapping.
- **Principle V (Data shapes)**: The `contracts/` files specify response payloads that match `types.ts` exactly. `ProjectOption.clientName` is documented as `null` until Spec 003. A `ContractShapeTests` integration test pins the shape (SC-011).
- **Principle VII (UI Locked)**: Deviation #1 is unchanged and remains the only deviation in this spec. The Phase 1 design did not introduce additional UI components beyond those listed (the page wrapper, the management modal, and the cell-replace confirmation dialog). The seven section components are referenced by import path only — no copies, no forks, no edits.
- **Principle VIII (API-First / forward-compat)**: Every new table carries `Id GUID`, `UpdatedAt`, `IsDeleted`. The server is authoritative for elapsed time; the client never persists timer state. DTOs are forward-compatible with React Native (no web-only types).
- **Q1 clarification**: Persisted in `data-model.md §2` (`Project`, `ProjectTask` minimal entities) and `contracts/projects.yaml` (lightweight CRUD).
- **Q2 clarification**: Persisted as the contract of `POST /timer/start` (idempotent return of the existing timer) and `POST /timer/stop` (server clock is the end-time source), and made explicit in `contracts/timer.yaml`.
- **Q3 clarification**: Persisted as the contract of `PATCH /timesheet/cell` in `contracts/timesheet.yaml`, including the confirmation-step pre-condition for multi-entry replacements.

No new violations were introduced during design. Plan is ready for `/speckit-tasks`.
