# Implementation Plan: Spec 003 — Projects and Clients

**Branch**: `004-projects-and-clients` | **Date**: 2026-05-18 | **Spec**: [spec.md](./spec.md)
**Input**: Feature specification from `specs/004-projects-and-clients/spec.md`

## Summary

Stand up the **Projects & Clients** section that turns the placeholder section route Spec 001 stubbed and the placeholder picker data Spec 002 anticipated into the real organizational backbone of TrackFlow: **Clients → Projects → Tasks**. On the **backend** (Onion / Clean): add a new `Client` rich entity to `TrackFlow.Domain`, **extend** the existing `Project` and `ProjectTask` entities Spec 002 stood up with the section's full field set (`description`, `status`, `budget`, `hourlyRate`, `startDate`, `deadline`, `teamMembers`, `colorAccent`, and on tasks `type`, `status`, `assignee`, `estimatedHours`, `dueDate`), introduce the `Budget` value object and the `ProjectStatus`/`TaskStatus`/`TaskType`/`BudgetType` enums, and add a tiny `UserPreferences` entity for the FR-005 "remember the last-selected client" behavior. The Application layer gains `IClientService`, an extended `IProjectService`, an extended `IProjectTaskService`, an `IClientReadModel` (full client-with-projects-and-health), an `IClientTimeSummaryQuery` (the Time Logged tab), an `IColorAccentAllocator`, an `IUserPreferencesService`, and FluentValidation rules for each request DTO. Infrastructure adds the new EF Core configurations, **one new migration** that creates `Clients`, `UserPreferences`, extends `Projects` and `ProjectTasks`, and backfills the existing Spec 002 Project rows with a per-user `"Personal"` default client. The new repositories use **LINQ projections only** (Constitution IV) to render the `Client`, `Project` (with `tasks[]` and `health`), `ClientTimeSummary` and `ProjectOption` DTO shapes that match `product-plan/sections/projects-and-clients/types.ts` exactly. The API gains `ClientsController`, an extended `ProjectsController`, an extended `ProjectTasksController`, and `UserPreferencesController`; every endpoint is JWT-scoped to the authenticated user (FR-051). The Spec 002 `GET /api/v1/projects` projection is updated to populate `ProjectOption.client` from the joined `Client.Name` so the Time Tracker picker (FR-030) groups by client without changing its wire shape.

On the **frontend**: replace `frontend/src/pages/sections/ProjectsAndClientsStub.tsx` with a real `ProjectsAndClientsPage.tsx` that wires the unchanged `product-plan/sections/projects-and-clients/` components — `ProjectsAndClients`, `ClientListPanel`, `ClientDetail`, `ProjectCard`, `TaskRow` — to live data through a small typed client and TanStack Query hooks. The page adds **three small auxiliary surfaces** that use only locked design tokens: a `NewClientDialog`, a `NewProjectDialog`, and a `NewTaskDialog` (Design OS does not export the forms themselves, only their callback surfaces — see Complexity Tracking #1). The page hosts the **"Show archived"** toggle state in a URL query param so it persists across reload (R-008). Every change writes through the existing TanStack Query client that Spec 002 introduced; the project / task mutation invalidations are extended to also invalidate the **Time Tracker's picker query** so a brand-new project appears in the timer flow within the same session (FR-032). The section is keyboard-navigable and passes the same `vitest-axe` gate Specs 001 and 002 enforce on both the 1280 px and 360 px viewports (FR-053, FR-054, SC-006).

Every new and extended entity carries `Guid` PK, `Timestamps`, `IsDeleted` (Constitution VIII). The Q1–Q5 clarifications are baked into the schema and the contracts: no `defaultBillable` on `Project`; free task status transitions; the time-entry write API is status-agnostic; `Task.Assignee` is constrained to the parent project's `TeamMembers`; `Project.ColorAccent` is auto-allocated server-side with a deterministic rotation and overridden via the project edit form's Recolor affordance.

## Technical Context

**Language/Version**: .NET 9 / C# 13 (backend, unchanged from Foundation & Spec 002); TypeScript 5.x on Node.js 22 LTS (frontend). React 19 + Vite, already installed by Shell + extended by Spec 002.

**Primary Dependencies** — backend: existing only — ASP.NET Core Web API, EF Core (SQL Server), ASP.NET Core Identity + JWT, FluentValidation, Serilog. **No new NuGet packages.** Frontend: existing only — `@tanstack/react-query` v5 + `date-fns` v3 introduced by Spec 002, plus `react-router-dom` v6, Vitest, `@testing-library/react` + `user-event`, `vitest-axe` from Shell. **No new npm packages.**

**Storage**: SQL Server via EF Core. **One new migration** `20260518_AddClientsAndProjectsExtensions` introduces:

- A new `Clients` table (full FR-001 / FR-003 surface).
- A new `UserPreferences` table (single row per user, holds `LastSelectedClientId`).
- Schema extensions on `Projects` (adds `ClientId NOT NULL` FK, `Description`, `Status`, `BudgetType`, `BudgetAmount`, `StartDate`, `Deadline`, `TeamMembersJson nvarchar(max)`; renames `Color` → `ColorAccent` *(see R-004 — column rename rather than new column)*).
- Schema extensions on `ProjectTasks` (adds `Type`, `Status`, `Assignee`, `EstimatedHours`, `DueDate`).
- A **data backfill** inside the migration: for every existing user that has at least one `Project` row, create a `"Personal"` client and `UPDATE Projects SET ClientId = <that user's Personal client>` before the `ALTER COLUMN ClientId NOT NULL` finalizes (R-003). No real users exist at this point in Phase 1 but the migration is written defensively.

No client-side persistence introduced. The Spec 001 `trackflow.session.v1` localStorage key continues to hold only the JWT (re-used as-is). The "last-selected client" lives **server-side** in `UserPreferences` (R-007) so the spec satisfies Constitution VIII's "no client-side business logic" and the "consumable by React Native without modification" rule.

**Testing** — backend: pure xUnit unit tests in `TrackFlow.Domain.Tests` for `Client`, the extended `Project`, the extended `ProjectTask`, the `Budget` value object, the four new enums, and the `ColorAccentRotation` pure function (no mocks, Constitution VI); xUnit + Moq + FluentAssertions on Application services with mocked repositories (`ClientServiceTests`, `ProjectServiceExtensionsTests`, `ProjectTaskServiceExtensionsTests`, `ClientTimeSummaryQueryTests`, `ColorAccentAllocatorTests`, `UserPreferencesServiceTests`); xUnit integration tests on the new API surface via `WebApplicationFactory` against a real SQL Server database (`ClientsEndpointsTests`, `ProjectsEndpointsExtensionsTests`, `ProjectTasksEndpointsExtensionsTests`, `ClientTimeSummaryEndpointTests`, `UserPreferencesEndpointTests`, plus an `AuthScopeTests` per FR-051 and a `ContractShapeTests` that pins every new DTO against `product-plan/sections/projects-and-clients/types.ts` per Constitution V). **Mocked persistence at the API layer remains forbidden** (Constitution VI).

Frontend: Vitest + Testing Library for `ProjectsAndClientsPage`, each of the three dialog components, the inline-edit handlers, the search debounce, the status dropdown, the "Show archived" toggle, the burn-bar color thresholds, the deadline chip variants, the per-client tab persistence, plus a `vitest-axe` gate over the full page on the 1280 px viewport AND a separate run at 360 px (FR-054, SC-006). Tests follow `product-plan/sections/projects-and-clients/tests.md`.

**Target Platform**: Web — desktop Chromium/Firefox/Safari latest, mobile/tablet from 360 px viewport upward (FR-054, SC-006). The .NET backend runs on the same Kestrel host Spec 000 stood up; no platform change.

**Project Type**: Web application — fourth vertical-slice feature on top of the Onion backend. Extends two existing slice surfaces (Spec 002 Time Tracker picker + entry rate snapshot) without breaking either.

**Performance Goals**: SC-001 (empty-workspace → first-tracked-minute → burn bar move in under 3 minutes); SC-002 (selecting a client renders the Projects tab in under 1 s at the 50/200/2 000 dataset); SC-003 (client-list filter result in under 150 ms at the same dataset); SC-004 (project / Time Logged / lifetime-stats reflect a new time entry within 2 s with no manual reload); SC-005 (100 % aggregate correctness on a 100-entry / 10-project audit dataset); SC-006 (zero serious / critical a11y violations at 1280 px AND 360 px). Backend endpoints serving the per-client `Project[]` with health and the `ClientTimeSummary` reads target a server-side p95 latency below ~200 ms on the SC-002 dataset (well within SC-002's full-render budget after network + render time). A `ContractShapeTests` integration test enforces wire-shape parity with `types.ts`.

**Constraints**: Constitution I — no new .NET projects. Constitution II — domain entities own their invariants (e.g., `Client.Rename`, `Project.Reschedule(start, deadline)`, `Project.SetStatus(newStatus)`, `Project.SetTeamMembers(...)` reconciles task assignees per FR-025, `Project.ChangeBudget(newBudget)`, `Budget` rejects non-positive amount, `ProjectTask.SetStatus` allows any → any per FR-021, `ProjectTask.Assign(memberName, parentTeam)` rejects when `memberName ∉ parentTeam`). Constitution III — every new service registered through the existing `AddApplicationServices` / `AddInfrastructureServices` extensions; no `new` for services. Constitution IV — entity-to-DTO mapping only via LINQ projections; no AutoMapper, no post-materialization mapping. Constitution V — DTOs match `product-plan/sections/projects-and-clients/types.ts` and `product-plan/data-shapes/overview.ts` exactly. Constitution VII — section components consumed unchanged from `product-plan/sections/projects-and-clients/`; three small forms are introduced under Complexity Tracking #1 per the Q5-noted "Recolor" + Q4-noted "assignee as dropdown" + create-flow form needs that Design OS does not export. Constitution VIII — GUIDs, `UpdatedAt`, `IsDeleted` on every new entity; no client-side business logic; the server is authoritative for health indicators and aggregates (FR-013, FR-050).

**Q1 clarification (drop `defaultBillable`)** — bakes into the schema: no `DefaultBillable` column on `Projects`. `ProjectTask.IsBillable` defaults to `true` on the entity constructor and the request DTO.

**Q2 clarification (free task status transitions)** — bakes into the domain: `ProjectTask.SetStatus(newStatus)` accepts any of the three statuses without precedence checks. The Phase 1 audit log is not implemented (deferred to Spec 007).

**Q3 clarification (status-agnostic time-entry writes)** — bakes into the contracts: the existing Spec 002 `POST /api/v1/time-entries` and `PATCH /api/v1/time-entries/{id}` write paths add **no** status-based validation. The only Status-aware filtering happens inside the Spec 002 `GET /api/v1/projects` projection (the picker now hides `completed` and `archived` by default unless `?includeInactive=true` is passed).

**Q4 clarification (assignee constrained to teamMembers)** — bakes into the domain: `Project.SetTeamMembers(newList)` returns the list of `ProjectTask`s whose `Assignee` was reconciled to `null`; the service applies the reconciliation in the same transaction. The Spec 003 task-create / task-update request validators reject an `assignee` that is not currently in the parent project's `TeamMembers`.

**Q5 clarification (auto-assign `ColorAccent` with override)** — bakes into the Application layer: `IColorAccentAllocator.Allocate(clientId)` is invoked inside `ProjectService.Create` to pick a color before persisting; the project edit form's PATCH body accepts an optional `colorAccent` field to override (only the Recolor affordance sets it). The create request DTO does **not** expose `colorAccent`.

**Scale/Scope**: Single-tenant (multi-tenancy is Spec 008). One user per session. Per-user data at the SC-002 ceiling: **50 clients, 200 projects, 2 000 time entries** (already in scope for Spec 002 reads as well); per the same SC-002 indexes plus the new ones below, the per-client `Project[]+health` read fans out to ≤ ~10 projects per client with their tasks (≤ ~5 per project) and runs a single grouped sum over the `TimeEntries.(UserId, ProjectId)` index to compute `loggedHours` / `loggedAmount` / `billableHours`. Approximately **24 new backend C# files** across the four layers + 1 EF Core migration; approximately **18 new frontend TypeScript modules** + 4 wired locked components + 3 lightweight dialogs; **4 new OpenAPI files** under `contracts/` (`clients.yaml`, `projects.yaml`, `tasks.yaml`, `user-preferences.yaml`) + 1 markdown contract for the Spec 002 picker evolution (`time-tracker-picker.md`).

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle | Check | Status |
|---|---|---|
| I. Onion / Clean Architecture | Does this feature require a new project? If yes, justify in Complexity Tracking. | ✅ Pass — no new projects. All new code fits in the four existing projects. `TrackFlow.Domain` adds no NuGet packages. Dependencies still point inward. |
| II. Rich Domain Models | Are domain behaviors in the entity, not the service? Are value objects used for rich concepts? | ✅ Pass — `Client.Rename`, `Client.UpdateContact`, `Project.Reschedule`, `Project.SetStatus`, `Project.SetTeamMembers` (returns the task-reconciliation list per FR-025), `Project.ChangeBudget`, `Project.Recolor`, `ProjectTask.SetStatus` (free transitions per Q2 / FR-021), `ProjectTask.Assign(memberName, parentTeam)` all mutate through entity methods that re-apply invariants and bump `UpdatedAt`. `Budget` is a new immutable value object (replaces, never mutates). The Q4-clarified assignee-subset invariant lives on `ProjectTask.Assign(...)` so the rule cannot be bypassed by any service. Application services only orchestrate. |
| III. SOLID + DI | No `new` for services. Per-layer extension methods register all dependencies. | ✅ Pass — every new interface (`IClientService`, `IClientReadModel`, `IClientTimeSummaryQuery`, the extended `IProjectService`, the extended `IProjectTaskService`, `IColorAccentAllocator`, `IUserPreferencesService`, plus the four new repository interfaces `IClientRepository`, `IUserPreferencesRepository`, and the extended `IProjectRepository` / `IProjectTaskRepository`) is registered in `AddApplicationServices` / `AddInfrastructureServices`. Controllers receive dependencies through constructor injection only. Interfaces are small and single-responsibility (e.g., `IColorAccentAllocator` exposes one method). |
| IV. LINQ Projections | Mapping done at query level? No AutoMapper? No post-materialization mapping? | ✅ Pass — every new repository / query method returns DTOs through `.Select(e => new SomeDto { … })` projections inside `IQueryable` chains; nothing maps after `.ToListAsync()` / `.FirstOrDefaultAsync()`. The `ClientWithProjectsDto` projection includes the nested `tasks[]` array via a sub-`Select` (one round-trip). `ClientTimeSummaryDto` is computed via a single grouped projection. The Spec 002 `GET /api/v1/projects` projection is extended in place to populate `client.name` from the joined Client; no second `Select`. No AutoMapper / Mapster / object-mapper added. A `ContractShapeTests` integration test pins DTO shapes against `types.ts`. |
| V. Data Shapes as Contracts | Does the DTO exactly match `product-plan/data-shapes/` or the section's `types.ts`? | ✅ Pass — every endpoint's response DTO is a 1:1 projection of an interface in `product-plan/sections/projects-and-clients/types.ts` (`Client`, `Project`, `Task`, `HealthIndicators`, `Budget`, `ClientTimeSummary`, `ProjectTimeSummaryEntry`). The Spec 002 `ProjectOption.client` field is now populated from the joined `Client.Name`. Property names stay camelCase via the default ASP.NET Core JSON serializer. No extra fields. The Q1 clarification dropping `defaultBillable` keeps the DTOs an exact mirror of `types.ts`. |
| VI. Test Discipline | Domain = unit (no mocks), Application = mocked unit, API = integration (real DB). | ✅ Pass — see Technical Context. Domain tests cover the new entity invariants, the `Budget` value object, the four new enums' parsing, and the `ColorAccentRotation` pure function without mocks. Application tests mock only repositories. API tests run against a real SQL Server through `WebApplicationFactory` (no in-memory provider, no mocked DbContext). `AuthScopeTests` covers FR-051 cross-user isolation on every new endpoint. |
| VII. UI Locked | No new components invented. Sourcing only from `product-plan/shell/` and `product-plan/sections/`. | ⚠️ **Justified deviation — see Complexity Tracking #1.** All section components (`ProjectsAndClients`, `ClientListPanel`, `ClientDetail`, `ProjectCard`, `TaskRow`) are imported unchanged from `product-plan/sections/projects-and-clients/`. Three small dialog components — `NewClientDialog`, `NewProjectDialog`, `NewTaskDialog` — are introduced for the `onCreateClient` / `onCreateProject` / `onCreateTask` callbacks the section exposes but does not implement (per the Design OS handoff `03-projects-and-clients.md` "Flow 1/2/4 — form/modal appears" guidance). The dialogs use only locked design tokens (violet/amber/emerald/sky/rose/slate; Space Grotesk / Inter; lucide icons) and are auxiliary content, not new section components. |
| VIII. API-First | GUID IDs, `UpdatedAt`, `IsDeleted` present? No client-side business logic? JWT stateless? | ✅ Pass — `Client`, the extended `Project`, the extended `ProjectTask`, and `UserPreferences` all carry GUID PKs (`Guid.NewGuid()` at construction), `Timestamps`, and `IsDeleted` (default `false`). Soft-delete remains uniform. The only client-side computation introduced is per-tab persistence of the active detail tab (UI state) and the search debounce; neither is business logic. JWT remains stateless. The Spec 002 entry-rate snapshot (FR-033) means rate changes do not retroactively mutate historical entries. |

**Verdict**: All gates pass with one documented deviation (Constitution VII — three dialog components). See Complexity Tracking below.

## Project Structure

### Documentation (this feature)

```text
specs/004-projects-and-clients/
├── plan.md                  # This file (/speckit-plan output)
├── spec.md                  # Feature specification (with Clarifications session)
├── research.md              # Phase 0 output (this run)
├── data-model.md            # Phase 1 output (this run)
├── quickstart.md            # Phase 1 output (this run)
├── contracts/               # Phase 1 output (this run)
│   ├── README.md            # Pointer to Foundation + Shell + Spec 002 contracts; index of this spec's contracts
│   ├── clients.yaml         # Client CRUD + per-client time-summary read
│   ├── projects.yaml        # Extended Project CRUD + per-client Project[] with health
│   ├── tasks.yaml           # Extended Task CRUD
│   ├── user-preferences.yaml # Last-selected client read/write
│   └── time-tracker-picker.md # How Spec 002's GET /projects evolves (populated client, status filter)
├── checklists/
│   └── requirements.md      # Created by /speckit-specify
└── tasks.md                 # Phase 2 output (created by /speckit-tasks, NOT here)
```

### Source Code (repository root)

```text
TrackFlow/                                  # repo root (monorepo)
├── src/                                    # .NET backend — Onion layout, unchanged at the .sln level
│   ├── TrackFlow.Domain/
│   │   ├── Common/                         # EXISTING — Timestamps, Entity<T>
│   │   ├── ValueObjects/                   # NEW additions
│   │   │   └── Budget.cs                   # { BudgetType Type, decimal Amount }; ctor enforces Amount > 0
│   │   ├── Clients/                        # NEW folder
│   │   │   ├── Client.cs                   # Rich entity; Rename / UpdateContact / SoftDelete
│   │   │   └── ClientAvatarPalette.cs      # Pure helper for avatarColor allocation (mirrors Project.ColorAccent rotation)
│   │   ├── Projects/                       # EXISTING from Spec 002 — extended in place
│   │   │   ├── Project.cs                  # EXTEND — add ClientId, Description, Status, Budget, HourlyRate, StartDate, Deadline, TeamMembers, ColorAccent (rename from Color). Add Reschedule, SetStatus, SetTeamMembers, ChangeBudget, Recolor, UpdateRate, UpdateDescription behavior.
│   │   │   ├── ProjectTask.cs              # EXTEND — add Type, Status, Assignee, EstimatedHours, DueDate. Add SetStatus, Assign, SetEstimate, SetDueDate, ToggleType behavior.
│   │   │   ├── ProjectStatus.cs            # NEW — enum { Active, OnHold, Completed, Archived } + ToWire / FromWire helpers
│   │   │   ├── TaskStatus.cs               # NEW — enum { Open, InProgress, Done } + wire helpers
│   │   │   ├── TaskType.cs                 # NEW — enum { Category, Deliverable } + wire helpers
│   │   │   └── BudgetType.cs               # NEW — enum { Time, Money } + wire helpers
│   │   ├── Preferences/                    # NEW folder
│   │   │   └── UserPreferences.cs          # { UserId, LastSelectedClientId? }; SetLastSelectedClient(clientId?)
│   │   └── Abstractions/                   # EXISTING — extend with new repository interfaces
│   │       ├── IClientRepository.cs        # NEW
│   │       ├── IUserPreferencesRepository.cs # NEW
│   │       ├── IProjectRepository.cs       # EXTEND — add ListByClient, GetByIdWithTasks
│   │       └── IProjectTaskRepository.cs   # EXTEND — add ListByProject; ClearAssigneeByName (FR-025 reconciliation)
│   │
│   ├── TrackFlow.Application/
│   │   ├── Extensions/
│   │   │   └── ServiceCollectionExtensions.cs # EXTEND — register the new services
│   │   ├── Clients/                        # NEW folder
│   │   │   ├── DTOs/
│   │   │   │   ├── ClientDto.cs            # Mirrors types.ts Client (without nested projects)
│   │   │   │   ├── ClientWithStatsDto.cs   # ClientDto + projectCountByStatus + totalHours + totalAmount (Overview tab)
│   │   │   │   ├── ClientListItemDto.cs    # Compact left-panel row
│   │   │   │   ├── CreateClientRequest.cs
│   │   │   │   └── UpdateClientRequest.cs
│   │   │   ├── IClientService.cs           # Create / Update / GetById / List (+ search filter) / GetWithStats
│   │   │   ├── ClientService.cs
│   │   │   ├── IClientReadModel.cs         # Read-only — full Client with projects[] and health (for the Detail panel Projects tab)
│   │   │   ├── ClientReadModel.cs
│   │   │   ├── IClientTimeSummaryQuery.cs  # Time Logged tab — per-project totals + summary
│   │   │   ├── ClientTimeSummaryQuery.cs
│   │   │   └── Validators/
│   │   │       ├── CreateClientValidator.cs
│   │   │       └── UpdateClientValidator.cs
│   │   ├── Projects/                       # EXISTING from Spec 002 — extended in place
│   │   │   ├── DTOs/                       # EXTEND
│   │   │   │   ├── ProjectDto.cs           # NEW — full section view (matches types.ts Project; includes tasks[] and health)
│   │   │   │   ├── ProjectOptionDto.cs     # EXTEND — `client` is now populated (string | null) from joined Client.Name
│   │   │   │   ├── HealthIndicatorsDto.cs  # NEW — { burnPercent, isOverBudget, daysUntilDeadline }
│   │   │   │   ├── BudgetDto.cs            # NEW — { type, amount } wire flattening of Budget VO
│   │   │   │   ├── CreateProjectRequest.cs # EXTEND — { clientId, name, description, status?, budget, hourlyRate, startDate, deadline, teamMembers[] }; NO colorAccent (R-006)
│   │   │   │   └── UpdateProjectRequest.cs # EXTEND — all editable fields optional + colorAccent for the Recolor affordance
│   │   │   ├── IProjectService.cs          # EXTEND — Create now takes the new request; AddTeamMember / RemoveTeamMember; Reschedule; SetStatus; ChangeBudget; Recolor
│   │   │   ├── ProjectService.cs           # EXTEND — Create invokes IColorAccentAllocator; SetTeamMembers cascades to ClearAssigneeByName
│   │   │   ├── IProjectTaskService.cs      # EXTEND — Create now takes type/status?/assignee?/estimatedHours?/dueDate?; Assign / SetStatus / SetEstimate / SetDueDate
│   │   │   ├── ProjectTaskService.cs       # EXTEND — Assign validates against parent project's TeamMembers
│   │   │   ├── IColorAccentAllocator.cs    # NEW — `string Allocate(IEnumerable<string> existingForClient)`
│   │   │   ├── ColorAccentAllocator.cs     # Pure rotation over the palette (no DB calls); injected with the palette
│   │   │   └── Validators/                 # EXTEND
│   │   │       ├── CreateProjectValidator.cs
│   │   │       ├── UpdateProjectValidator.cs
│   │   │       ├── CreateTaskValidator.cs
│   │   │       └── UpdateTaskValidator.cs
│   │   └── Preferences/                    # NEW folder
│   │       ├── DTOs/
│   │       │   ├── UserPreferencesDto.cs
│   │       │   └── UpdateUserPreferencesRequest.cs
│   │       ├── IUserPreferencesService.cs  # Get / Set
│   │       └── UserPreferencesService.cs
│   │
│   ├── TrackFlow.Infrastructure/
│   │   ├── Extensions/
│   │   │   └── ServiceCollectionExtensions.cs # EXTEND — register IClientRepository, IUserPreferencesRepository, the new services, and the palette singleton
│   │   ├── Persistence/
│   │   │   ├── ApplicationDbContext.cs     # EXTEND — DbSet<Client>, DbSet<UserPreferences>
│   │   │   ├── Configurations/             # EXTEND
│   │   │   │   ├── ClientConfiguration.cs  # NEW
│   │   │   │   ├── ProjectConfiguration.cs # EXTEND — ClientId FK, Budget owned type, TeamMembersJson value converter, ColorAccent column rename
│   │   │   │   ├── ProjectTaskConfiguration.cs # EXTEND — Status/Type enum-as-string, Assignee, EstimatedHours, DueDate
│   │   │   │   └── UserPreferencesConfiguration.cs # NEW
│   │   │   └── Migrations/
│   │   │       └── 20260518_AddClientsAndProjectsExtensions.cs  # Single migration; includes a defensive "Personal" client backfill for any existing Spec 002 Projects
│   │   ├── Clients/                        # NEW folder
│   │   │   ├── ClientRepository.cs         # LINQ projections only; Search / List / Get / Update
│   │   │   └── Queries/
│   │   │       ├── ClientListItemsQuery.cs # Left-panel list with project counts (uncached, projected)
│   │   │       ├── ClientWithStatsQuery.cs # Overview-tab read with derived stats
│   │   │       └── ClientTimeSummaryQuery.cs # Time Logged-tab read
│   │   ├── Projects/                       # EXISTING — extend in place
│   │   │   ├── ProjectRepository.cs        # EXTEND — ListByClientWithTasksAndHealth projection; the Spec 002 picker projection now includes the joined Client.Name
│   │   │   └── ProjectTaskRepository.cs    # EXTEND — ClearAssigneeByName (transactional reconciliation per FR-025)
│   │   └── Preferences/                    # NEW folder
│   │       └── UserPreferencesRepository.cs
│   │
│   └── TrackFlow.API/
│       ├── Controllers/
│       │   ├── ClientsController.cs        # NEW — GET (list+search) / POST / GET /{id} / PATCH /{id} / GET /{id}/time-summary
│       │   ├── ProjectsController.cs       # EXTEND — POST/PATCH now consume the extended DTOs; GET /clients/{clientId}/projects (full ProjectDto[] with tasks + health); GET /projects (existing — picker — now populates client and filters by status)
│       │   ├── ProjectTasksController.cs   # EXTEND — POST/PATCH consume the extended DTOs; assignee-vs-team validation surfaced as 400
│       │   └── UserPreferencesController.cs # NEW — GET / PUT
│       ├── Extensions/
│       │   └── ServiceCollectionExtensions.cs # No change beyond what AddApplicationServices / AddInfrastructureServices already wire
│       └── Program.cs                      # No change
│
├── tests/
│   ├── TrackFlow.Domain.Tests/             # Pure entity + value-object unit tests (no mocks)
│   │   ├── ValueObjects/
│   │   │   └── BudgetTests.cs              # Type+Amount invariants; reject Amount <= 0
│   │   ├── Clients/
│   │   │   └── ClientTests.cs              # Create / Rename / UpdateContact / SoftDelete invariants
│   │   └── Projects/
│   │       ├── ProjectExtensionTests.cs    # Reschedule / SetStatus / ChangeBudget / SetTeamMembers (reconciliation list)
│   │       ├── ProjectTaskExtensionTests.cs # SetStatus free transitions; Assign rejects non-member; SetEstimate validates >= 0
│   │       ├── ProjectStatusTests.cs / TaskStatusTests.cs / TaskTypeTests.cs / BudgetTypeTests.cs
│   │       └── ColorAccentRotationTests.cs # Pure rotation logic — no DB
│   │
│   ├── TrackFlow.Application.Tests/        # xUnit + Moq + FluentAssertions; mocked repos
│   │   ├── Clients/
│   │   │   ├── ClientServiceTests.cs       # Create rejects dup-name (case/trim); Update propagates; uniqueness scope per user
│   │   │   ├── ClientReadModelTests.cs     # Returns projects ordered per FR-042; "Show archived" toggle propagates
│   │   │   └── ClientTimeSummaryQueryTests.cs # Per-project totals + summary correctness on fixed inputs
│   │   ├── Projects/
│   │   │   ├── ProjectServiceExtensionsTests.cs # Create invokes IColorAccentAllocator; SetTeamMembers triggers ClearAssigneeByName
│   │   │   ├── ProjectTaskServiceExtensionsTests.cs # Assign validates against parent team; free status transitions
│   │   │   ├── ColorAccentAllocatorTests.cs # No-collision for first N projects per client; round-robin fallback
│   │   │   └── ProjectPickerProjectionTests.cs # Spec 002 picker now groups by client, hides completed/archived by default
│   │   └── Preferences/
│   │       └── UserPreferencesServiceTests.cs # First read returns empty; Set persists; Get returns persisted value
│   │
│   └── TrackFlow.API.Tests/                # Integration via WebApplicationFactory + real SQL Server
│       └── ProjectsAndClients/
│           ├── ClientsEndpointsTests.cs
│           ├── ClientTimeSummaryEndpointTests.cs
│           ├── ProjectsEndpointsExtensionsTests.cs       # POST extended DTO; GET /clients/{id}/projects with health; picker now populates client
│           ├── ProjectTasksEndpointsExtensionsTests.cs   # Extended POST/PATCH; assignee-not-in-team → 400 with field error
│           ├── UserPreferencesEndpointTests.cs
│           ├── ContractShapeTests.cs                     # Pins new DTOs against types.ts
│           ├── AuthScopeTests.cs                         # Per FR-051 — no cross-user reads/writes on every new endpoint
│           └── SoftDeleteCascadeTests.cs                 # Client/Project/Task soft-delete behavior (R-011)
│
├── frontend/                               # Vite + React + TS + Tailwind v4
│   ├── package.json                        # NO new dependencies
│   ├── vite.config.ts                      # No change
│   └── src/
│       ├── main.tsx                        # No change (QueryClientProvider already added by Spec 002)
│       │
│       ├── api/
│       │   ├── client.ts                   # EXTEND — typed fetchers for clients / extended projects+tasks / preferences
│       │   └── projectsAndClients/         # NEW folder
│       │       ├── clients.ts              # list / create / get / patch / timeSummary
│       │       ├── projects.ts             # listByClient / create / patch / setStatus / recolor
│       │       ├── tasks.ts                # create / patch / setStatus / assign
│       │       └── preferences.ts          # get / put
│       │
│       ├── hooks/                          # NEW additions alongside Spec 002's hooks
│       │   ├── useClients.ts               # list + search (300 ms debounce)
│       │   ├── useClient.ts                # get one + tabs state
│       │   ├── useClientProjects.ts        # listByClient (depends on selected client)
│       │   ├── useClientTimeSummary.ts     # for Time Logged tab
│       │   ├── useProjectMutations.ts      # create / patch / setStatus / recolor (invalidates ProjectOption picker too)
│       │   ├── useTaskMutations.ts         # create / patch / setStatus / assign (invalidates the parent project)
│       │   └── useUserPreferences.ts       # get / put with optimistic update for last-selected-client
│       │
│       ├── lib/
│       │   ├── colorAccent.ts              # NEW — the palette enum + helper to validate a string is in the palette
│       │   ├── budgetCompute.ts            # NEW — burnPercent / isOverBudget thresholds (mirrors server semantics for the optimistic-update path)
│       │   └── deadlineFormat.ts           # NEW — "Due today" / "Xd" / "Xd overdue" formatter using date-fns
│       │
│       ├── pages/
│       │   ├── projects-and-clients/       # NEW folder
│       │   │   ├── ProjectsAndClientsPage.tsx # Replaces ProjectsAndClientsStub; wires <ProjectsAndClients> to live data
│       │   │   ├── NewClientDialog.tsx     # name + industry + email + phone? + website? + notes?
│       │   │   ├── NewProjectDialog.tsx    # name + description? + budgetType + budgetAmount + hourlyRate + startDate + deadline + teamMembers[] (NO colorAccent per R-006)
│       │   │   └── NewTaskDialog.tsx       # name + type + (assignee dropdown from project.teamMembers) + estimatedHours? + dueDate? + billable
│       │   └── sections/
│       │       └── ProjectsAndClientsStub.tsx # REMOVED — replaced in the route table by the real page
│       │
│       └── __tests__/                      # Vitest + RTL — extends Spec 002's setup
│           ├── api/projectsAndClients/     # Thin contract tests (response shape vs types.ts)
│           ├── hooks/                      # Hook tests with a mocked QueryClient
│           ├── pages/projects-and-clients/
│           │   ├── ProjectsAndClientsPage.test.tsx        # Full flow including tab persistence, search debounce, status dropdown, Show archived toggle
│           │   ├── NewClientDialog.test.tsx               # Form validation, dup-name 400 surfaced inline
│           │   ├── NewProjectDialog.test.tsx              # Budget/hourlyRate/start<deadline validation
│           │   └── NewTaskDialog.test.tsx                 # Assignee dropdown sourced from project.teamMembers; estimatedHours >= 0
│           └── a11y/
│               └── projectsAndClientsScreens.axe.test.tsx # Section + each dialog at 1280px and 360px viewports
│
└── product-plan/                           # READ-ONLY (Constitution VII) — unchanged
```

**Structure Decision**: Backend changes follow the **Onion layering exactly** — a new `Clients/` folder appears under each of `Domain`, `Application`, and `Infrastructure`; the existing `Projects/` folder is extended in place (the Spec 002 surface remains valid, the new fields land on the same entities). The API surface adds one new controller (`ClientsController`) and one new controller (`UserPreferencesController`); the existing `ProjectsController` and `ProjectTasksController` add new endpoints and extended request bodies without renaming or removing any existing route. The single new EF Core migration extends Spec 002's tables and adds two new ones; the migration history stays linear. On the frontend, the locked `ProjectsAndClients` composite ships with its own subcomponents — `ProjectsAndClientsPage` is the only **integration** layer above them and the only place callbacks are wired; the three new dialogs are colocated under the page folder so the section's entry point owns its full surface. Tests mirror the source tree one level deep (the convention Spec 001 and Spec 002 established). The Domain `Task` entity remains `ProjectTask` per the Spec 002 naming decision to avoid the `System.Threading.Tasks.Task` collision; the JSON property name remains `task` to honor the section's `types.ts` shape.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|--------------------------------------|
| **#1 — Three small dialog components (`NewClientDialog`, `NewProjectDialog`, `NewTaskDialog`) live in `frontend/src/pages/projects-and-clients/` rather than in `product-plan/`** — surfaces a tension with Constitution Principle VII ("No new UI components may be invented outside of a dedicated UI refinement spec"). | The Design OS export `sections/projects-and-clients/` provides the `onCreateClient` / `onCreateProject` / `onCreateTask` **callback** surfaces and prescribes "form/modal appears" flows in `instructions/incremental/03-projects-and-clients.md`, but it does **not** export the form/modal components themselves. Without them, the empty-state branches of the section dead-end (no way to create a first client) and Spec 003's demo cannot be reached (Constitution: "Each spec ends with a demo"). The dialogs are constrained to (a) the locked color palette, (b) the locked font stack, (c) the locked lucide icon set, (d) zero edits anywhere under `product-plan/`. They are intentionally minimal — the smallest viable form per callback — and will be **superseded by a future UI refinement spec** when Design OS exports the equivalent form components. | **Alternative A — "import form components from Spec 002's `ManageProjectsModal`"**: rejected because that modal is a single all-in-one project + task editor scoped to Spec 002's minimal `Project` shape; reusing it would require widening its surface to cover the full Spec 003 Project / Task fields and re-running Spec 002 visual tests against a moved target. **Alternative B — "block creation entirely; seed clients via SQL"**: rejected because it removes user-facing value from the spec and breaks the demo. **Alternative C — "inline forms inside the section components"**: rejected because it requires editing `product-plan/`, violating Principle VII outright. **Alternative D — "redirect to a separate page per create flow"**: rejected because it breaks the two-panel UX the Design OS section is built around. |

## Post-Design Re-evaluation

After Phase 1 artifacts (`research.md`, `data-model.md`, `contracts/`, `quickstart.md`) were generated, the Constitution Check above was re-evaluated.

- **Principle I (Onion)**: No new project was introduced during Phase 1 design. The new folders all live inside the four existing projects.
- **Principle II (Rich domain)**: The data model placed every invariant on the entity. `Client` constructor validates name / industry / email; `Client.Rename`, `Client.UpdateContact`, `Client.SoftDelete` are entity methods. The extended `Project` entity owns `Reschedule` (`deadline >= startDate`), `SetStatus`, `SetTeamMembers` (returns the reconciliation list per FR-025), `ChangeBudget` (replaces the `Budget` VO), `Recolor`, `UpdateRate`. The extended `ProjectTask` entity owns `SetStatus` (free transitions per Q2), `Assign(memberName, parentTeam)` (rejects when `memberName ∉ parentTeam` per Q4), `SetEstimate`, `SetDueDate`. `Budget` is constructed-or-fails. `ColorAccentAllocator` is a pure Application-layer function so the Domain stays free of palette state.
- **Principle IV (LINQ projections)**: Every contracted DTO maps to a `Select(e => new SomeDto { … })` projection in the corresponding repository / query (`data-model.md §6` enumerates the projection points). The data model contains no example of post-materialization mapping. The Spec 002 `ProjectOption` projection is **extended in place** to populate `client = p.Client.Name` rather than introducing a second mapping pass.
- **Principle V (Data shapes)**: The `contracts/` files specify response payloads that match `types.ts` exactly. The Q1 clarification keeps `defaultBillable` out. `ProjectOption.client` is now non-null when a Client exists, satisfying the Spec 002 forward-declaration. A `ContractShapeTests` integration test pins the shape.
- **Principle VII (UI Locked)**: Deviation #1 is unchanged and remains the only deviation in this spec. The Phase 1 design did not introduce additional UI components beyond those listed (the page wrapper and the three dialogs). The section components are referenced by import path only — no copies, no forks, no edits.
- **Principle VIII (API-First / forward-compat)**: Every new table carries `Id GUID`, `Timestamps`, `IsDeleted`. The "last selected client" lives server-side (`UserPreferences`). Health indicators are computed server-side. DTOs are forward-compatible with React Native (no web-only types).
- **Q1 clarification**: Persisted in `data-model.md §2` (no `DefaultBillable` field) and the request DTOs in `contracts/projects.yaml`.
- **Q2 clarification**: Persisted in `data-model.md §2.3` (`ProjectTask.SetStatus` accepts any → any) and `contracts/tasks.yaml` (no precedence rules in the PATCH schema).
- **Q3 clarification**: Persisted as a deliberate non-change to Spec 002's time-entry write contracts and a `time-tracker-picker.md` note in `contracts/` explaining the picker-only nature of the status filter.
- **Q4 clarification**: Persisted in `data-model.md §2.3` (`ProjectTask.Assign(memberName, parentTeam)` invariant) and `contracts/tasks.yaml` (request body documents the constraint; 400 with field error when violated).
- **Q5 clarification**: Persisted in `data-model.md §2.2` (`Project.ColorAccent` set at create time only by allocator) and `contracts/projects.yaml` (create body omits `colorAccent`; patch body accepts it).

No new violations were introduced during design. Plan is ready for `/speckit-tasks`.
