# Implementation Plan: Spec 004 — Dashboard

**Branch**: `005-dashboard` | **Date**: 2026-05-21 | **Spec**: [spec.md](./spec.md)
**Input**: Feature specification from `specs/005-dashboard/spec.md`

## Summary

Stand up the **Dashboard** — the at-a-glance command center at `/dashboard` — by replacing the route-table stub `DashboardStub.tsx` with a real `DashboardPage.tsx` that wires the unchanged exported `Dashboard` composite from `product-plan/sections/dashboard/` to a **single new server-side aggregate read**. The dashboard introduces **no new domain entities**; it is pure read-only aggregation over the already-shipped `TimeEntry`, `ActiveTimer`, `Project`, `ProjectTask`, `Client`, and `UserPreferences` rows. The only schema change is one additive column on the existing `UserPreferences` row: `DailyHoursGoal int NOT NULL DEFAULT 8` (range 1–24).

On the **backend** (Onion / Clean), all five regions of the dashboard payload are served from a single endpoint `GET /api/v1/dashboard?tz={IANA}` returning the wire shape `DashboardDto` that matches `product-plan/sections/dashboard/types.ts` exactly (`activeTimer`, `daySummary`, `weekSummary`, `activeProjects`, `recentActivity`). The Application layer gains **one orchestrator** `IDashboardService` whose single method `GetAsync(userId, ianaTz, ct)` composes five independent **LINQ projections** in `TrackFlow.Infrastructure.Dashboard.Queries`:

- `ActiveTimerProjection` — projects the running `ActiveTimer` to the section's `ActiveTimer` shape (re-uses the existing Spec 002 `TimerProjection` but adds the `projectName` / `clientName` joins the dashboard surface demands).
- `DaySummaryQuery` — sums `TimeEntries` whose local-zone date equals today, plus the in-progress running-timer elapsed time when the timer's `startedAt` falls today (per FR-021).
- `WeekSummaryQuery` — groups time entries by local-zone date over the current local week (Mon–Sun) into seven `DayBreakdown` rows; includes the running timer's in-progress contribution in today's row (FR-034).
- `ActiveProjectsQuery` — reuses Spec 003's `ClientProjectsQuery` projection (the health + budget computation already proven there) but applied across **all** of the user's `Active` projects, ordered by the FR-040 health-severity rule.
- `ActivityFeedQuery` — unions three sources within a 30-day lookback window: `time-entry` events from `TimeEntries`, `timer-start` / `timer-stop` events from a new minimal `TimerEvent` projection (see below), and synthetic `project-status` events computed at query time per FR-052. Returns the top 20 by descending timestamp with the documented tie-break order.

Two technical issues fall out of the activity-feed source. First, **Spec 002's `ActiveTimer` is a single-row "current state" table** that is overwritten on each `Start`. To surface historical `timer-start` and `timer-stop` events for the past 30 days, we add a new **`TimerEvent`** append-only domain entity (`{ UserId, Kind ∈ {Start, Stop}, OccurredAt, ProjectId?, ProjectTaskId?, IsBillable, HourlyRate?, Description }`) and an `ITimerEventRepository`. The existing `TimerService.StartAsync` / `StopAsync` are extended to append one `TimerEvent` per call inside the same DB transaction. This is the only **new domain entity** in this spec (Complexity Tracking #1). Second, the `project-status` synthetic events depend on each project's **current** `burnPercent` / `daysUntilDeadline`; we compute these in the same LINQ pass as `ActiveProjectsQuery` (a single grouped sum keyed on `(UserId, ProjectId)` over `TimeEntries`) so the dashboard endpoint stays a single round trip.

A new helper `IDashboardClock : IClock` is not introduced; the existing `IClock.UtcNow` plus a tiny pure helper `LocalCalendar.TodayIn(ianaTz)` / `WeekStartIn(ianaTz)` (one file, no DI surface) compute local-zone day / week boundaries. Time-zone resolution: the request supplies the IANA tz; if absent we fall back to `UserPreferences.TimeZone` if set, else `"UTC"`. (Spec 002 already accepts `tz` as a query string parameter; we follow the same convention.)

The `UserPreferences` extension adds `DailyHoursGoal int NOT NULL DEFAULT 8` in a single new migration `20260521_AddDailyHoursGoal`. No editor UI is exposed (the field is set in DB until a future profile spec ships); the existing `UserPreferencesController` is left untouched for now — the dashboard reads the column through the existing `IUserPreferencesService.GetAsync` projection extended by one field.

The API gains **one new controller** `DashboardController` with one route `GET /api/v1/dashboard`. JWT-scoped to the authenticated user (FR-002). The endpoint is the only new wire surface in this spec.

On the **frontend**, the existing route-table entry already points at `/dashboard`; we replace `pages/sections/DashboardStub.tsx` with a real `pages/dashboard/DashboardPage.tsx` that:

1. Calls a new `useDashboard()` TanStack Query hook with `refetchInterval: 60_000`, `refetchIntervalInBackground: false`, `refetchOnWindowFocus: true` (per FR-091a's poll-when-focused rule).
2. Wires the unchanged `<Dashboard />` composite from `product-plan/sections/dashboard/` to the payload, plus a tiny client-side per-second tick for `ActiveTimer.elapsedSeconds` so the Timer Card stays alive between polls.
3. Routes the six callback props (`onTimerStart` / `onTimerStop` / `onLogTime` / `onCreateInvoice` / `onViewProject` / `onViewAllActivity`) — start / stop reuse Spec 002's existing `useTimerMutations`; log-time and view-projects are pure route changes; create-invoice and view-all-activity fire a toast confirming "Ships in Spec 005" (per the spec's Q3 clarification).
4. Renders a single full-page error UI with a manual **Retry** button on endpoint failure (per FR-094 / Q5), and per-region skeletons during the initial fetch.
5. Invalidates the new `qk.dashboard()` query key inside the existing TanStack Query mutation graph (extending Spec 003's R-019 invalidation map): every `useTimerMutations`, `useTimeEntryMutations`, `useProjectMutations`, and `useTaskMutations` mutation now also invalidates `['dashboard']`. **The dashboard's TanStack invalidation is the only frontend change inside Specs 002 / 003 — no DTO shapes, no domain methods, no entity columns change there.**

Tests follow the same per-layer discipline established by Specs 002 / 003: pure Domain unit tests for the new `TimerEvent` entity, the `LocalCalendar` pure helper, and the `dailyHoursGoal` invariant on `UserPreferences`; Application-layer Moq tests for `DashboardService` orchestration and each of the five projection helper services; API-layer integration tests via `WebApplicationFactory` against real SQL Server covering the five region projections, the 30-day cutoff, the time-zone parameter, the four synthetic event variants, the FR-040 sort, the running-timer-contributes-to-day rule, the auth-scope rule, and a `DashboardContractShapeTests` that pins `DashboardDto` against `product-plan/sections/dashboard/types.ts`. Frontend Vitest + RTL tests cover the page wiring, the 60 s poll mount/pause/resume, the client-side timer tick, the per-region skeletons, the full-page error + retry path, the toast-on-deferred-action paths, the keyboard focus order, and a `vitest-axe` gate at 1280 px AND 360 px (FR-092 / SC-005).

Every new entity carries `Guid` PK, `Timestamps`, `IsDeleted` (Constitution VIII). Clarifications Q1–Q8 from `spec.md` are baked into the schema and contracts: `DaySummary.goalPercent` is computed from `UserPreferences.DailyHoursGoal` (Q1); project-status events are computed at query time (Q2); Spec 005 deferred actions surface as toast notifications without navigation (Q3); the activity feed is bounded to the **last 30 days** for real events while synthetic events are unbounded (Q6); all synthetic events carry `timestamp = now` (Q7); the dashboard polls every 60 seconds while focused (Q5); the "Timer running…" quick action routes to the Time Tracker without starting a second timer (Q4); endpoint failure renders a single full-page error + manual retry, and the endpoint stays a single aggregate read (Q8).

## Technical Context

**Language/Version**: .NET 9 / C# 13 (backend, unchanged from Foundation + Specs 002 / 003); TypeScript 5.x on Node.js 22 LTS (frontend). React 19 + Vite, already installed; no version bumps.

**Primary Dependencies** — backend: existing only — ASP.NET Core Web API, EF Core (SQL Server), ASP.NET Core Identity + JWT, FluentValidation, Serilog. **No new NuGet packages.** Frontend: existing only — `@tanstack/react-query` v5, `date-fns` v3 (introduced by Spec 002), `react-router-dom` v6, Vitest, `@testing-library/react` + `user-event`, `vitest-axe`. **No new npm packages.**

**Storage**: SQL Server via EF Core. **One new migration** `20260521_AddDailyHoursGoalAndTimerEvents` introduces:

- A new `TimerEvents` table (append-only journal of timer start/stop events used by the activity feed's 30-day lookback projection). Columns: `Id GUID`, `UserId GUID`, `Kind tinyint` (0 = Start, 1 = Stop), `OccurredAt datetime2`, `ProjectId GUID NULL`, `ProjectTaskId GUID NULL`, `IsBillable bit`, `HourlyRate decimal(18,2) NULL`, `Description nvarchar(2000)`, `CreatedAt datetime2`, `UpdatedAt datetime2`, `IsDeleted bit`. Indexes: `IX_TimerEvents_UserId_OccurredAt_Desc` (the activity-feed scan); `IX_TimerEvents_UserId_Kind_OccurredAt` (debug / future audit). No backfill — historical timer events before this migration simply do not appear in the activity feed (acceptable on day one).
- A new column `DailyHoursGoal int NOT NULL DEFAULT 8` on `UserPreferences`. The default value satisfies FR-060 ("default 8 for existing rows that lack it"). A `CHECK (DailyHoursGoal BETWEEN 1 AND 24)` constraint enforces the spec range.

No client-side persistence introduced. The dashboard refetches on poll and on the existing TanStack invalidation map; no new localStorage / IndexedDB keys.

**Testing** — backend: pure xUnit unit tests in `TrackFlow.Domain.Tests` for `TimerEvent` (invariants on `Kind`, `OccurredAt`, `Description` length cap), the extended `UserPreferences.SetDailyHoursGoal` (1 ≤ goal ≤ 24, throws on bounds violation), and the pure `LocalCalendar` helper (Monday-week math, DST transitions across all four boundary days, Mar/Nov in `America/New_York` and `Australia/Sydney`); xUnit + Moq + FluentAssertions in `TrackFlow.Application.Tests` for `DashboardService` (orchestration of the five projection helpers, time-zone fallback chain, error propagation) and each of the five projection helper Application services (`DaySummaryQueryTests`, `WeekSummaryQueryTests`, `ActiveProjectsQueryTests`, `ActivityFeedQueryTests`, `ActiveTimerProjectionTests`); xUnit integration tests in `TrackFlow.API.Tests` via `WebApplicationFactory` against a real SQL Server: `DashboardEndpointTests` (the happy path, empty workspace, the SC-007 fresh-account case, the four synthetic-event variants, the 30-day lookback cutoff, the running-timer-contributes-to-today rule, the time-zone parameter, the FR-040 sort), `DashboardAuthScopeTests` (per FR-002 — no cross-user reads), `DashboardContractShapeTests` (pins `DashboardDto` against `product-plan/sections/dashboard/types.ts` so Constitution V is enforced by CI), `TimerEventsJournalTests` (TimerService.Start and Stop each append exactly one TimerEvent within the same transaction; a Stop without a prior Start does not log an orphan).

Frontend: Vitest + Testing Library for `DashboardPage` (full wiring including the toast-on-deferred-action paths and the focus order from FR-092), the `useDashboard` hook (60 s poll, pause when tab hidden, immediate refetch on focus return, no poll during initial load), the per-region skeleton states, the full-page error + manual retry path, the client-side per-second timer tick over a static fetched timer payload (verifies the tick is decoupled from the server poll), the `qk.dashboard()` invalidation map extension (each touching mutation invalidates the dashboard query), plus a `vitest-axe` gate over the page on the 1280 px viewport AND a separate run at 360 px (FR-092 / SC-005). Tests follow `product-plan/sections/dashboard/tests.md`.

**Target Platform**: Web — desktop Chromium/Firefox/Safari latest, mobile/tablet from 360 px viewport upward (FR-093, SC-005). The .NET backend runs on the same Kestrel host Spec 000 stood up; no platform change.

**Project Type**: Web application — fifth vertical-slice feature on top of the Onion backend. Pure read-only aggregation feature with one tiny append-only journal addition; does not modify any Spec 002 / 003 contract beyond extending two TimerService write paths to also append a TimerEvent.

**Performance Goals**:

- **SC-002**: dashboard endpoint returns full payload in **under 600 ms p95** with the 50-clients / 200-projects / 2000-time-entries dataset. The single round trip composes five LINQ projections; we depend on the existing indexes (`IX_TimeEntries_UserId_StartedAt`, `IX_Projects_UserId_Status`, `IX_Projects_UserId_ClientId`) plus the new `IX_TimerEvents_UserId_OccurredAt_Desc`. The `ActiveProjectsQuery` projection groups `TimeEntries` by `(UserId, ProjectId)` once and reuses the row count for both the active-projects health math and the project-status synthetic events.
- **SC-001**: dashboard re-render within **2 seconds** of any underlying write — backed by the TanStack invalidation extension in Spec 003 R-019 (no new polling needed for this one — the existing mutation map plus the immediate invalidation of `qk.dashboard()` covers it).
- **SC-003**: initial first-meaningful-paint **under 1.5 seconds** — the per-region skeleton renders synchronously on mount; the network round trip is the only blocker. With SC-002's 600 ms p95 backend budget plus a ~400 ms typical broadband round trip plus React render, 1.5 s is comfortably achievable.
- **SC-004**: aggregate correctness — enforced by `DashboardContractShapeTests` and the four-of-five Application-layer per-projection tests that each validate the hand-computed totals from a fixed 100-entry / 10-project dataset.
- **SC-005**: zero serious / critical axe violations at 1280 px AND 360 px — enforced by the `dashboardScreens.axe.test.tsx` gate, run in CI on both viewports (matches Spec 003's pattern).
- **SC-008**: dashboard is the post-login landing — already wired in `routes/AppRouter.tsx` (`RootRedirect` already navigates to `/dashboard`); a frontend integration test pins it.

**Constraints**:

- Constitution I — no new .NET projects.
- Constitution II — new `TimerEvent` is a rich domain entity (factory + invariants); the extended `UserPreferences.SetDailyHoursGoal` validates 1 ≤ value ≤ 24 inside the entity. The five projection helpers in `Infrastructure` carry **zero domain logic**; they are projection-only.
- Constitution III — every new service (`IDashboardService`, the five projection interfaces, `ITimerEventRepository`) is registered through the existing `AddApplicationServices` / `AddInfrastructureServices` extensions; no `new` for services.
- Constitution IV — entity-to-DTO mapping only via LINQ projections; no AutoMapper. The five projection queries each terminate in `.Select(e => new SomeDto { … })` inside the IQueryable chain.
- Constitution V — `DashboardDto` matches `product-plan/sections/dashboard/types.ts` exactly. A `DashboardContractShapeTests` integration test pins the wire shape (mirroring the Spec 003 `ContractShapeTests` pattern).
- Constitution VI — Domain unit tests for `TimerEvent`, `UserPreferences.SetDailyHoursGoal`, and `LocalCalendar` use zero mocks; Application tests mock only repositories and the IClock; API tests hit a real SQL Server through `WebApplicationFactory`. **No mocked DbContext anywhere.**
- Constitution VII — section components are consumed unchanged from `product-plan/sections/dashboard/`. **No new visible UI components are introduced** in this spec — the toast / banner for "Ships in Spec 005" reuses an already-available locked component (`@/shell/Toast` or `@/shell/InlineBanner` per the export). See **Complexity Tracking #2** for the one auxiliary surface this spec needs (the dashboard error-state component).
- Constitution VIII — `TimerEvent` carries `Guid` Id, `Timestamps`, `IsDeleted`. `UserPreferences.DailyHoursGoal` is forward-compatible with any future profile UI. No client-side business logic introduced (the per-second timer tick is presentation, not business: the server's `startedAt` is the source of truth and the tick is computed from `Date.now() - new Date(startedAt).getTime()`, never written back).

**Q1 clarification (daily-goal from UserPreferences)** — bakes into the schema: `UserPreferences.DailyHoursGoal int NOT NULL DEFAULT 8`, range 1–24, no editor UI in this spec.

**Q2 clarification (project-status events computed at query time, not persisted)** — bakes into Infrastructure: `ActivityFeedQuery` computes project-status events inline from the same projection that powers `ActiveProjectsQuery`. **No `project_events` table.**

**Q3 clarification (Spec 005 deferred actions surface as toasts)** — bakes into the frontend page: `onCreateInvoice` and `onViewAllActivity` callbacks dispatch a toast `"Invoicing ships in Spec 005"` / `"Full activity log ships in Spec 005"`; no route changes.

**Q4 clarification (Timer running… routes to Time Tracker)** — bakes into the frontend page: when `activeTimer !== null`, `onTimerStart` callback navigates to `/time-tracker` (does not call `useTimerMutations.startMutation`).

**Q5 clarification (60 s poll while focused)** — bakes into the `useDashboard` hook configuration.

**Q6 clarification (30-day lookback for real events; project-status unbounded)** — bakes into `ActivityFeedQuery`: time-entry source filters by `endedAt >= now - 30 days`; TimerEvent source filters by `OccurredAt >= now - 30 days`; project-status synthetic events have no time filter.

**Q7 clarification (project-status events carry timestamp = now)** — bakes into `ActivityFeedQuery`: every synthetic event's `Timestamp` is set to `clock.UtcNow`.

**Q8 clarification (single full-page error + retry; endpoint stays single read)** — bakes into the frontend page: a single React error boundary wraps the `<Dashboard />` composite and renders the error UI; the endpoint MUST stay a single `GET /api/v1/dashboard` aggregate read.

**Scale/Scope**: Single-tenant (multi-tenancy is Spec 008). One user per session. Per-user data at the SC-002 ceiling — **50 clients, 200 projects, 2000 time entries** — plus an estimated **~50–200 TimerEvent rows** per user per 30-day window (≤ ~10 timer sessions per day × 30 days × 2 events). The dashboard endpoint fans out:

- 1 `ActiveTimer` lookup (single row by `UserId`).
- 1 `TimeEntries` scan filtered by `UserId AND StartedAt >= weekStartUtc` for day + week summaries (≤ ~50–100 rows in the worst case).
- 1 `TimeEntries` grouped sum by `(UserId, ProjectId)` for active-projects health (≤ 200 groups).
- 1 `TimerEvents` scan filtered by `UserId AND OccurredAt >= now - 30d` capped at `TOP 20` (≤ ~200 rows in the worst case).
- 1 `TimeEntries` scan filtered by `UserId AND EndedAt >= now - 30d` capped at `TOP 20` for the activity feed's time-entry source (≤ ~300 rows in the worst case).
- 1 `UserPreferences` lookup (single row).

Total: 6 round trips in the worst case (the .NET 9 EF Core query splitting choice; we will use `AsSingleQuery()` where it doesn't blow up the cartesian, and `AsSplitQuery()` for the `ActiveProjectsQuery`-with-tasks join). With all the indexes above, p95 < 600 ms is achievable on the SC-002 dataset.

Approximately **18 new backend C# files** across the four layers + 1 EF Core migration; approximately **9 new frontend TypeScript modules** + 1 replaced page + 1 small auxiliary error UI; **1 new OpenAPI file** under `contracts/` (`dashboard.yaml`) + 1 markdown contract for the existing `UserPreferences` schema extension (`user-preferences-extension.md`).

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle | Check | Status |
|---|---|---|
| I. Onion / Clean Architecture | Does this feature require a new project? If yes, justify in Complexity Tracking. | ✅ Pass — no new projects. All new code fits in the four existing projects. `TrackFlow.Domain` adds no NuGet packages. Dependencies still point inward. The new `TimerEvent` entity lives under the existing `Domain/TimeTracking/` folder. |
| II. Rich Domain Models | Are domain behaviors in the entity, not the service? Are value objects used for rich concepts? | ✅ Pass — `TimerEvent` is a sealed class with a private parameterless constructor and two static factory methods `LogStart(...)` / `LogStop(...)` that validate every input on the way in and bump `Timestamps`. The extended `UserPreferences.SetDailyHoursGoal(int value, IClock clock)` enforces 1 ≤ value ≤ 24 on the entity itself, never on the service. Application services only orchestrate; the projection helpers (`DaySummaryQuery` et al.) are projection-only and live in `Infrastructure`, not in the Application layer's behavioral surface. No new value objects are needed — the data model is purely aggregations of existing VOs (`Money`, `TimeRange`). |
| III. SOLID + DI | No `new` for services. Per-layer extension methods register all dependencies. | ✅ Pass — every new interface (`IDashboardService`, `IDaySummaryQuery`, `IWeekSummaryQuery`, `IActiveProjectsQuery`, `IActivityFeedQuery`, `IActiveTimerForDashboardProjection`, `ITimerEventRepository`) is registered in `AddApplicationServices` / `AddInfrastructureServices`. The `DashboardController` receives `IDashboardService` through constructor injection only. Interfaces are small and single-responsibility (one method each). The existing `TimerService` gets a new constructor parameter `ITimerEventRepository` (DI-friendly extension, no `new`). |
| IV. LINQ Projections | Mapping done at query level? No AutoMapper? No post-materialization mapping? | ✅ Pass — every new query terminates in `.Select(e => new SomeDto { … })` inside the IQueryable chain. The `ActiveProjectsQuery` projection includes the `health` indicators as nested `HealthIndicatorsDto { burnPercent, isOverBudget, daysUntilDeadline }` computed via grouped subqueries inside the same projection. No mapping after `.ToListAsync()` / `.FirstOrDefaultAsync()`. No AutoMapper / Mapster / object-mapper added. `DashboardContractShapeTests` pins the wire shape against `types.ts`. |
| V. Data Shapes as Contracts | Does the DTO exactly match `product-plan/data-shapes/` or the section's `types.ts`? | ✅ Pass — `DashboardDto` is a 1:1 projection of `DashboardProps` (minus the callbacks) from `product-plan/sections/dashboard/types.ts`. Each nested DTO (`ActiveTimerDto` — extended with `projectName` / `clientName`, `DaySummaryDto`, `WeekSummaryDto`, `DayBreakdownDto`, `ActiveProjectDto`, `ProjectHealthDto`, `BudgetDto`, `ActivityEventDto`) mirrors the corresponding interface exactly. Property names stay camelCase via the default serializer. No extra fields. The existing `TrackFlow.Application.TimeTracking.DTOs.ActiveTimerDto` is **not** the dashboard's wire shape — the existing record has fields the dashboard payload omits (`IsRunning`, `Project: ProjectRefDto?`, `Task: TaskRefDto?`). To keep both contracts faithful, the dashboard introduces its own `DashboardActiveTimerDto` (R-001). |
| VI. Test Discipline | Domain = unit (no mocks), Application = mocked unit, API = integration (real DB). | ✅ Pass — see Technical Context. Domain tests cover `TimerEvent` and the extended `UserPreferences.SetDailyHoursGoal` and the pure `LocalCalendar` helper without mocks. Application tests mock only repositories and the `IClock`. API tests run against a real SQL Server through `WebApplicationFactory` (no in-memory provider, no mocked DbContext). `DashboardAuthScopeTests` covers FR-002 cross-user isolation on the new endpoint. |
| VII. UI Locked | No new components invented. Sourcing only from `product-plan/shell/` and `product-plan/sections/`. | ⚠️ **Justified deviation — see Complexity Tracking #2.** All section components (`Dashboard`, `TimerCard`, `WeeklyChart`, `DashboardProjectCard`, `ActivityFeed`) are imported unchanged from `product-plan/sections/dashboard/`. One small auxiliary surface — `DashboardErrorState` — is introduced for the FR-094 full-page error UI (the Design OS export does not provide an explicit error-state component; only loading skeletons inside the section). The toast for deferred Spec 005 actions reuses the existing locked `Toast` component already shipped with the shell (no new component). |
| VIII. API-First | GUID IDs, `UpdatedAt`, `IsDeleted` present? No client-side business logic? JWT stateless? | ✅ Pass — `TimerEvent` carries `Guid` PK (`Guid.NewGuid()` at construction), `Timestamps`, `IsDeleted` (default `false`). Soft-delete is uniform. The only client-side computation introduced is the per-second `elapsedSeconds` tick on the Timer Card; this is presentation (derived from `Date.now() - startedAt`, never written back) — server-side `startedAt` remains authoritative. JWT remains stateless. The endpoint is forward-compatible with React Native (DTO is plain JSON, no web-only types). |

**Verdict**: All gates pass with two documented deviations (Complexity Tracking #1 — new `TimerEvent` entity; #2 — one auxiliary `DashboardErrorState` component).

## Project Structure

### Documentation (this feature)

```text
specs/005-dashboard/
├── plan.md                  # This file (/speckit-plan output)
├── spec.md                  # Feature specification (with Clarifications session)
├── research.md              # Phase 0 output (this run)
├── data-model.md            # Phase 1 output (this run)
├── quickstart.md            # Phase 1 output (this run)
├── contracts/               # Phase 1 output (this run)
│   ├── README.md            # Pointer to Specs 000/001/002/003 contracts; index of this spec's contracts
│   ├── dashboard.yaml       # GET /api/v1/dashboard — full DashboardDto wire shape
│   └── user-preferences-extension.md # The DailyHoursGoal column addition to UserPreferences
├── checklists/
│   └── requirements.md      # Created by /speckit-specify
└── tasks.md                 # Phase 2 output (created by /speckit-tasks, NOT here)
```

### Source Code (repository root)

```text
TrackFlow/                                  # repo root (monorepo)
├── src/                                    # .NET backend — Onion layout, unchanged at the .sln level
│   ├── TrackFlow.Domain/
│   │   ├── Common/                         # EXISTING — Timestamps, IClock, Entity<T>
│   │   ├── ValueObjects/                   # EXISTING — Money, TimeRange, EmailAddress
│   │   ├── TimeTracking/                   # EXISTING — extended in place
│   │   │   ├── ActiveTimer.cs              # NO CHANGE
│   │   │   ├── TimeEntry.cs                # NO CHANGE
│   │   │   ├── TimerEvent.cs               # NEW — sealed class { Id, UserId, Kind, OccurredAt, ProjectId?, ProjectTaskId?, IsBillable, HourlyRate?, Description, Timestamps, IsDeleted }; factories LogStart / LogStop; cap Description at 2000 chars
│   │   │   └── TimerEventKind.cs           # NEW — enum { Start = 0, Stop = 1 }
│   │   ├── Preferences/                    # EXISTING — extended in place
│   │   │   └── UserPreferences.cs          # EXTEND — add `int DailyHoursGoal` (default 8) + `SetDailyHoursGoal(int value, IClock clock)` invariant 1..24
│   │   └── Abstractions/                   # EXISTING — extended with one new repository interface
│   │       └── ITimerEventRepository.cs    # NEW — AppendAsync, ListRecentAsync(userId, lookbackUtc, top, ct)
│   │
│   ├── TrackFlow.Application/
│   │   ├── Extensions/
│   │   │   └── ServiceCollectionExtensions.cs # EXTEND — register IDashboardService, the five projection helper interfaces
│   │   ├── Dashboard/                      # NEW folder
│   │   │   ├── DTOs/
│   │   │   │   ├── DashboardDto.cs                  # Wraps all five regions; mirrors DashboardProps minus callbacks
│   │   │   │   ├── DashboardActiveTimerDto.cs       # The dashboard's shape (with projectName + clientName); distinct from the existing Spec 002 ActiveTimerDto (see R-001)
│   │   │   │   ├── DaySummaryDto.cs
│   │   │   │   ├── WeekSummaryDto.cs
│   │   │   │   ├── DayBreakdownDto.cs
│   │   │   │   ├── ActiveProjectDto.cs
│   │   │   │   ├── ProjectHealthDto.cs
│   │   │   │   ├── DashboardBudgetDto.cs            # { type, amount } — the section's wire shape; distinct from the existing money-only BudgetDto (R-002)
│   │   │   │   └── ActivityEventDto.cs              # { id, type, timestamp, title, description, projectName?, clientName?, durationSeconds?, billable?, severity? }
│   │   │   ├── IDashboardService.cs        # GetAsync(userId, ianaTz, ct) — single method
│   │   │   ├── DashboardService.cs         # Orchestrates the five projection helpers
│   │   │   ├── IDaySummaryQuery.cs         # Read-only per-region helper
│   │   │   ├── IWeekSummaryQuery.cs
│   │   │   ├── IActiveProjectsQuery.cs
│   │   │   ├── IActivityFeedQuery.cs
│   │   │   ├── IActiveTimerForDashboardProjection.cs # Distinct from Spec 002's ITimerProjection because the dashboard's DTO carries projectName/clientName
│   │   │   └── LocalCalendar.cs            # Pure helper — TodayIn(ianaTz, utcNow), WeekStartIn(ianaTz, utcNow) -> DateOnly, ToUtcRange(localDate, ianaTz) -> (DateTimeOffset, DateTimeOffset); no DI surface
│   │   ├── Preferences/                    # EXISTING — DTO extended
│   │   │   ├── DTOs/
│   │   │   │   └── UserPreferencesDto.cs   # EXTEND — add `int DailyHoursGoal`
│   │   │   └── UserPreferencesService.cs   # EXTEND — Get projection now includes DailyHoursGoal; no PATCH change in this spec
│   │   └── TimeTracking/                   # EXISTING — TimerService extended
│   │       └── TimerService.cs             # EXTEND — Start and Stop each append a TimerEvent via ITimerEventRepository (same transaction). No public API change.
│   │
│   ├── TrackFlow.Infrastructure/
│   │   ├── Extensions/
│   │   │   └── ServiceCollectionExtensions.cs # EXTEND — register ITimerEventRepository, the five projection helper implementations
│   │   ├── Persistence/
│   │   │   ├── ApplicationDbContext.cs     # EXTEND — DbSet<TimerEvent>
│   │   │   ├── Configurations/             # EXTEND
│   │   │   │   ├── TimerEventConfiguration.cs  # NEW — table + indexes
│   │   │   │   └── UserPreferencesConfiguration.cs # EXTEND — DailyHoursGoal column with CHECK constraint and default value
│   │   │   └── Migrations/
│   │   │       └── 20260521_AddDailyHoursGoalAndTimerEvents.cs  # Single migration; adds the column + new table + indexes
│   │   ├── TimeTracking/                   # EXISTING — extended with one repository
│   │   │   └── Queries/
│   │   │       └── TimerEventRepository.cs # NEW — append + list-recent (LINQ projection over TimerEvents)
│   │   ├── Dashboard/                      # NEW folder — all five projection queries
│   │   │   └── Queries/
│   │   │       ├── ActiveTimerForDashboardProjection.cs  # Joins ActiveTimer ⨝ Project ⨝ Client to populate projectName / clientName
│   │   │       ├── DaySummaryQuery.cs                    # SUM TimeEntries WHERE LocalDate(StartedAt, tz) = todayLocal; + running-timer contribution
│   │   │       ├── WeekSummaryQuery.cs                   # GROUP TimeEntries BY LocalDate over the current local week
│   │   │       ├── ActiveProjectsQuery.cs                # Active projects + nested health, ordered by FR-040 severity
│   │   │       └── ActivityFeedQuery.cs                  # Union of TimerEvents, TimeEntries, synthetic project-status events; TOP 20
│   │   └── Preferences/                    # EXISTING — projection extended
│   │       └── UserPreferencesRepository.cs # EXTEND — projection includes DailyHoursGoal
│   │
│   └── TrackFlow.API/
│       ├── Controllers/
│       │   └── DashboardController.cs      # NEW — GET /api/v1/dashboard?tz={IANA}
│       ├── Extensions/
│       │   └── ServiceCollectionExtensions.cs # No change beyond what AddApplicationServices / AddInfrastructureServices already wire
│       └── Program.cs                      # No change
│
├── tests/
│   ├── TrackFlow.Domain.Tests/             # Pure entity + value-object unit tests (no mocks)
│   │   ├── TimeTracking/
│   │   │   ├── TimerEventTests.cs          # LogStart / LogStop invariants; Description length cap; Kind enum mapping
│   │   │   └── TimerEventKindTests.cs      # Wire-format mapping
│   │   ├── Preferences/
│   │   │   └── UserPreferencesGoalTests.cs # SetDailyHoursGoal valid range 1..24; throws on 0, 25, negative; Touch bumps Timestamps
│   │   └── Common/
│   │       └── LocalCalendarTests.cs       # TodayIn / WeekStartIn under DST transitions in 4 zones; UTC fallback; Monday-week math
│   │
│   ├── TrackFlow.Application.Tests/        # xUnit + Moq + FluentAssertions; mocked repos + IClock
│   │   └── Dashboard/
│   │       ├── DashboardServiceTests.cs                # Orchestration: empty workspace returns zeros / nulls; tz fallback chain (param → UserPreferences → "UTC"); propagates 404 if user has no preferences row (auto-creates one with defaults)
│   │       ├── DaySummaryQueryTests.cs                 # Hand-computed totals over a fixed dataset; running-timer contribution
│   │       ├── WeekSummaryQueryTests.cs                # 7-day breakdown including zero-days; DST week containing a transition
│   │       ├── ActiveProjectsQueryTests.cs             # FR-040 severity sort; budget burn thresholds 80% / 100%; deadline math
│   │       ├── ActivityFeedQueryTests.cs               # Union shape; 30-day cutoff for real events; synthetic events always emitted; TOP 20 tie-break order; 4 project-status variants
│   │       └── ActiveTimerForDashboardProjectionTests.cs # null when no running timer; populates projectName / clientName when project is set; null projectName / clientName when timer has no project
│   │
│   └── TrackFlow.API.Tests/                # Integration via WebApplicationFactory + real SQL Server
│       └── Dashboard/
│           ├── DashboardEndpointTests.cs           # Happy path; empty workspace (SC-007); fresh-account; 30-day cutoff; running-timer contribution; tz parameter; FR-040 sort
│           ├── DashboardAuthScopeTests.cs          # Per FR-002 — no cross-user reads
│           ├── DashboardContractShapeTests.cs      # Pins DashboardDto vs types.ts (mirrors Spec 003 ContractShapeTests)
│           ├── TimerEventsJournalTests.cs          # TimerService.Start / Stop each append one TimerEvent; same transaction; orphan-Stop does not log
│           └── DailyHoursGoalMigrationTests.cs     # Migration sets DEFAULT 8; CHECK constraint rejects 0 and 25 at DB level
│
├── frontend/                               # Vite + React + TS + Tailwind v4
│   ├── package.json                        # NO new dependencies
│   ├── vite.config.ts                      # No change
│   └── src/
│       ├── main.tsx                        # No change (QueryClientProvider already in place)
│       │
│       ├── api/
│       │   ├── client.ts                   # NO CHANGE (the new dashboard fetcher lives in its own folder)
│       │   └── dashboard/                  # NEW folder
│       │       └── dashboard.ts            # GET /api/v1/dashboard — typed fetcher
│       │
│       ├── hooks/                          # EXTEND
│       │   ├── queryKeys.ts                # EXTEND — add `dashboard: () => ['dashboard'] as const`
│       │   ├── useDashboard.ts             # NEW — useQuery with refetchInterval: 60_000, refetchIntervalInBackground: false, refetchOnWindowFocus: true
│       │   ├── useTimerMutations.ts        # EXTEND — onSuccess invalidations now also invalidate qk.dashboard()
│       │   ├── useTimeEntryMutations.ts    # EXTEND — same
│       │   ├── useProjectMutations.ts      # EXTEND — same
│       │   └── useTaskMutations.ts         # EXTEND — same
│       │
│       ├── lib/
│       │   └── elapsed.ts                  # NEW — pure `elapsedSecondsFrom(startedAtIso, now: Date): number` helper for the client-side timer tick
│       │
│       ├── pages/
│       │   ├── sections/
│       │   │   └── DashboardStub.tsx       # REMOVED — replaced in routeTable by the real page
│       │   └── dashboard/                  # NEW folder
│       │       ├── DashboardPage.tsx       # Wires <Dashboard /> to useDashboard + the six callback props; handles loading / error / per-region skeletons
│       │       └── DashboardErrorState.tsx # Tiny full-page error UI with Retry button (Complexity Tracking #2)
│       │
│       ├── routes/
│       │   └── AppRouter.tsx               # EXTEND — replace `DashboardStub` import with `DashboardPage`; route table unchanged
│       │
│       └── __tests__/                      # Vitest + RTL — extends Specs 002 / 003 setup
│           ├── api/dashboard/
│           │   └── dashboard.contract.test.ts          # Thin shape test (response vs types.ts)
│           ├── hooks/
│           │   ├── useDashboard.test.ts                # 60 s poll mount/pause/resume; refetchOnWindowFocus
│           │   └── dashboardInvalidation.test.ts       # Each touching mutation invalidates qk.dashboard()
│           ├── pages/dashboard/
│           │   ├── DashboardPage.test.tsx              # Full wiring: callbacks, skeletons, error+retry, deferred-action toasts, focus order
│           │   ├── DashboardPage.timerTick.test.tsx    # Client-side elapsed seconds increments independent of poll
│           │   └── DashboardPage.empty.test.tsx        # SC-007 — fresh account renders zeros without errors
│           └── a11y/
│               └── dashboardScreens.axe.test.tsx       # vitest-axe gate at 1280px and 360px
│
└── product-plan/                           # READ-ONLY (Constitution VII) — unchanged
```

**Structure Decision**: Backend follows the **Onion layering exactly** — the new `Dashboard/` folder under `Application` houses the orchestrator + DTOs + projection-helper interfaces; the new `Dashboard/Queries/` folder under `Infrastructure` houses the five LINQ projection implementations. The new `TimerEvent` entity colocates with the rest of TimeTracking under `Domain/TimeTracking/`. The single new EF Core migration extends one existing table (`UserPreferences`) and adds one new table (`TimerEvents`); the migration history stays linear. The new `DashboardController` is added; no existing controller is modified. The existing `TimerService` is the only Application service touched, gaining one new constructor dependency (`ITimerEventRepository`) and one append per Start / Stop. **No Spec 002 or Spec 003 wire contract is broken or extended in this spec** — every existing endpoint returns the same payload as before. On the frontend the locked `Dashboard` composite is the only section component touched; the new `DashboardPage` is the **only** integration layer above it; the one auxiliary `DashboardErrorState` lives under the same page folder. Tests mirror the source tree one level deep (matching Specs 001 / 002 / 003).

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|--------------------------------------|
| **#1 — One new domain entity `TimerEvent` (append-only journal of timer start/stop events) in `TrackFlow.Domain/TimeTracking/`.** The spec's overview claims "no new domain entities"; this is a tension with the wider claim. | The activity feed must surface historical `timer-start` and `timer-stop` events within the **last 30 days** (FR-051 #2, Q6). Spec 002's `ActiveTimer` table is a single-row "current state" surface that is overwritten on each Start; it cannot reconstruct history. Without the journal, every prior timer would be invisible to the feed (the feed could only ever show the *currently running* timer's start event). The journal is intentionally minimal — append-only, no rich behavior beyond `LogStart` / `LogStop` factories, no read API beyond `ListRecentAsync`. It is a strict subset of what a future audit log (Spec 007) would carry, and the column set is compatible so Spec 007 can absorb it without a re-migration. | **Alternative A — "derive timer events from `TimeEntries`":** rejected because every `TimeEntry` carries the *stop* moment (`endedAt`) but not the start moment as an event timestamp — the feed would lose the chronological pair Design OS calls for. Also, an in-progress timer has no entry yet, so its start would never surface. **Alternative B — "compute from `ActiveTimer.Timestamps.UpdatedAt`":** rejected because `Update` (e.g., changing the description mid-session) also touches `UpdatedAt`, polluting the history. **Alternative C — "use Spec 007's eventual audit log instead":** rejected because Spec 007 is Phase 2 and Phase 1's dashboard cannot wait for it; the journal here is the smallest viable forward-compatible step. **Alternative D — "store ad-hoc as nullable columns on `TimeEntries`":** rejected because in-progress timers have no `TimeEntry` row. |
| **#2 — One auxiliary frontend component `DashboardErrorState.tsx`** lives in `frontend/src/pages/dashboard/` rather than in `product-plan/` — surfaces a tension with Constitution Principle VII ("No new UI components may be invented outside of a dedicated UI refinement spec"). | The Design OS export `sections/dashboard/` provides per-region loading-skeleton states inside the composite components but does not export an explicit full-page error state. Without it, FR-094's "single full-page error state with an explicit retry button" cannot be honored, and SC-007's "no blank-but-broken cells" rule has no graceful failure surface. The component is constrained to (a) the locked color palette (`slate`, `violet`, `amber`), (b) the locked font stack (Space Grotesk / Inter), (c) the locked lucide icon set (`AlertTriangle`, `RefreshCw`), (d) zero edits anywhere under `product-plan/`. It is intentionally minimal — a single column, a heading, a description, and one `<button>` — and will be **superseded by a future UI refinement spec** when Design OS exports an equivalent error component. | **Alternative A — "render a blank page with a console error":** rejected because it violates FR-094 and SC-007 outright. **Alternative B — "reuse the shell's existing `NotFoundStub` styling":** rejected because `NotFoundStub` is shaped for a different message and offers no retry affordance; bending it would creep its own scope. **Alternative C — "inline the error UI in `DashboardPage.tsx` without a dedicated component":** rejected because the error state needs its own a11y story (live region, focusable retry, keyboard order) and warrants the test isolation a dedicated component gives. **Alternative D — "redirect to `/login` on 5xx":** rejected because it confuses a transient backend failure with an auth failure and disrupts the user's session. |

## Post-Design Re-evaluation

After Phase 1 artifacts (`research.md`, `data-model.md`, `contracts/`, `quickstart.md`) were generated, the Constitution Check above was re-evaluated.

- **Principle I (Onion)**: No new project was introduced during Phase 1 design. The new folders all live inside the four existing projects.
- **Principle II (Rich domain)**: The data model placed every invariant on the entity. `TimerEvent.LogStart` / `LogStop` factories validate all inputs at construction; the entity has no setters. `UserPreferences.SetDailyHoursGoal` enforces 1 ≤ value ≤ 24 on the entity itself. The pure `LocalCalendar` helper carries no DB or domain state. All projection helpers in `Infrastructure` are projection-only; no business logic leaks down.
- **Principle IV (LINQ projections)**: Every contracted DTO maps to a `Select(e => new SomeDto { … })` projection in the corresponding query class. `data-model.md §5` enumerates each projection point with its IQueryable terminus. No example of post-materialization mapping. The dashboard's `ActiveProjectsQuery` reuses (does not duplicate) the burn / health math from Spec 003's `ClientProjectsQuery` by extracting a shared `ProjectHealthExpression` static expression-tree builder (R-005).
- **Principle V (Data shapes)**: The `contracts/dashboard.yaml` file specifies the response payload that matches `types.ts` exactly. The dashboard's own `DashboardActiveTimerDto` and `DashboardBudgetDto` exist precisely to avoid corrupting the existing Spec 002 / 003 contracts (R-001, R-002). A `DashboardContractShapeTests` integration test pins the shape.
- **Principle VII (UI Locked)**: Deviations #1 and #2 are unchanged. Phase 1 design introduced no additional UI components beyond `DashboardErrorState`. The section components are referenced by import path only — no copies, no forks, no edits.
- **Principle VIII (API-First / forward-compat)**: Every new entity carries `Id GUID`, `Timestamps`, `IsDeleted`. The new `DailyHoursGoal` column is `NOT NULL DEFAULT 8` — forward-compatible with any future profile UI. The endpoint is forward-compatible with React Native (DTO is plain JSON, no web-only types). The server is authoritative for all aggregates; the client only ticks the timer display.
- **Q1 clarification**: Persisted in `data-model.md §1.2` (`UserPreferences.DailyHoursGoal int NOT NULL DEFAULT 8`, CHECK 1..24) and `contracts/user-preferences-extension.md`.
- **Q2 clarification**: Persisted in `data-model.md §5.4` (`ActivityFeedQuery` computes synthetic events inline) and `contracts/dashboard.yaml` (no `project_events` reference).
- **Q3 clarification**: Persisted as a deliberate non-change to Spec 005's eventual routes and a note in `DashboardPage.tsx` wiring that `onCreateInvoice` / `onViewAllActivity` dispatch a toast rather than navigate.
- **Q4 clarification**: Persisted in `DashboardPage.tsx` wiring — `onTimerStart` when `activeTimer !== null` routes to `/time-tracker` and does not call `startMutation`.
- **Q5 clarification**: Persisted in `useDashboard.ts` (`refetchInterval: 60_000`, `refetchIntervalInBackground: false`, `refetchOnWindowFocus: true`).
- **Q6 clarification**: Persisted in `data-model.md §5.4` (real-event lookback window of 30 days; project-status synthetic events unbounded).
- **Q7 clarification**: Persisted in `data-model.md §5.4` (synthetic event `Timestamp = clock.UtcNow`).
- **Q8 clarification**: Persisted in `DashboardPage.tsx` (single error boundary + full-page retry UI; endpoint stays single read; `contracts/dashboard.yaml` defines only one route).

No new violations were introduced during design. Plan is ready for `/speckit-tasks`.
