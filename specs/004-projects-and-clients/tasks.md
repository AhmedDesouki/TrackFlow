# Tasks: Spec 003 — Projects and Clients

**Input**: Design documents from `D:\Side_PRJs\TrackFlow\specs\004-projects-and-clients\`
**Branch**: `004-projects-and-clients`
**Prerequisites**: [`plan.md`](./plan.md), [`spec.md`](./spec.md), [`research.md`](./research.md), [`data-model.md`](./data-model.md), [`contracts/`](./contracts/), [`quickstart.md`](./quickstart.md)

**Tests**: This spec is test-mandatory per Constitution VI. Every Domain entity, every Application service, every API endpoint MUST have its corresponding test(s) listed as explicit tasks. Frontend tests follow `product-plan/sections/projects-and-clients/tests.md`.

**Organization**: Tasks are grouped by user story (US1, US2, US3, US4, US5) so each story can be implemented and validated independently. Within a story, follow the **Domain → Application → Infrastructure → API → Frontend** order; tests for each layer ride with that layer.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Different files, no dependency on incomplete tasks — safe to parallelize
- **[Story]**: `US1` / `US2` / `US3` / `US4` / `US5` — maps to the user story in [`spec.md`](./spec.md)
- Each task names exact file paths and points at the design document section that defines the answer

## Conventions for the implementing model

- **One task = one commit** (Constitution / Development Workflow). Commit message format: `[T###] short description`.
- Constitution rules (NEVER violate): **no `new` for services** (constructor inject), **no AutoMapper** (LINQ projections only), **no edits under `product-plan/`**, **Domain depends on nothing beyond .NET BCL**, every entity carries `Guid` PK + `Timestamps` + `IsDeleted`, every endpoint is JWT-scoped + 401-on-missing-token + cross-user 404.
- Where a task says "see data-model.md §X.Y", read that section before writing code — the field list, invariants, and behavior signatures are normative.
- For DTOs and request bodies: the wire shape is fixed by [`contracts/`](./contracts/) and `product-plan/sections/projects-and-clients/types.ts`. **Do not add or rename fields.**
- A11y rule: every new interactive UI element needs a label (FR-053). The axe gate runs in the polish phase but you may run `npm run test:axe` after each frontend task to catch issues early.

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Verify the branch baseline before extending it.

- [ ] T001 Verify branch state by running `git status` (expected: clean working tree on `004-projects-and-clients`) and `git log --oneline -5` (expected: see Spec 002 commits then the spec-kit artifacts from `/speckit-specify`, `/speckit-clarify`, `/speckit-plan`).
- [ ] T002 Verify Spec 002 baseline is green: `dotnet test TrackFlow.sln` and `cd frontend && npm run test -- --run` MUST both pass before any Spec 003 code change. If either fails, stop and report — the baseline must be solid before extending.
- [ ] T003 [P] Read in this order: [`plan.md`](./plan.md) §Technical Context + §Constitution Check, [`data-model.md`](./data-model.md) all sections, [`research.md`](./research.md) R-001 through R-019, [`contracts/README.md`](./contracts/README.md). Confirm you understand: (a) the four-layer Onion dependency direction, (b) the five locked DTO shapes from `types.ts`, (c) the Q1–Q5 clarifications baked into the plan.

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Domain primitives, schema migration, DI wiring, and frontend infrastructure that EVERY user story needs. **No user-story work begins until Phase 2 is complete.**

### Domain primitives — value objects and enums (parallel; pure code, no dependencies)

- [ ] T004 [P] Create enum `BudgetType` at `src/TrackFlow.Domain/ValueObjects/BudgetType.cs` per [`data-model.md`](./data-model.md) §3.4. Members: `Time, Money`. Sealed class with `static FromWire(string)` and `string ToWire()` matching `"time" | "money"` (dashed-lowercase) per R-016. Add `using System;` only.
- [ ] T005 [P] Create value object `Budget` at `src/TrackFlow.Domain/ValueObjects/Budget.cs` per [`data-model.md`](./data-model.md) §1.1. Record-like immutable type with `BudgetType Type` and `decimal Amount`. Private constructor + `static Budget Hours(decimal)` + `static Budget Money(decimal)`. Throw `DomainException` (existing in Foundation) when `Amount <= 0`. **No NuGet packages.**
- [ ] T006 [P] Create enum `ProjectStatus` at `src/TrackFlow.Domain/Projects/ProjectStatus.cs` per [`data-model.md`](./data-model.md) §3.1. Members: `Active, OnHold, Completed, Archived`. Add `static FromWire` / `ToWire` mapping to `"active" | "on-hold" | "completed" | "archived"` (note the dash in `on-hold`).
- [ ] T007 [P] Create enum `TaskStatus` at `src/TrackFlow.Domain/Projects/TaskStatus.cs` per [`data-model.md`](./data-model.md) §3.2. Members: `Open, InProgress, Done`. Wire mapping `"open" | "in-progress" | "done"`.
- [ ] T008 [P] Create enum `TaskType` at `src/TrackFlow.Domain/Projects/TaskType.cs` per [`data-model.md`](./data-model.md) §3.3. Members: `Category, Deliverable`. Wire `"category" | "deliverable"`.
- [ ] T009 [P] Create generic JSON converter `DashedLowercaseEnumConverter<T>` at `src/TrackFlow.API/Json/DashedLowercaseEnumConverter.cs`. It extends `System.Text.Json.Serialization.JsonConverter<T>` and uses the enum's `FromWire`/`ToWire` static methods via reflection (cache the `MethodInfo` per closed generic type). Add unit-test-friendly behavior: parse is case-insensitive and accepts both dashed-lowercase and PascalCase for forward-compat.
- [ ] T010 Register all four converters in `src/TrackFlow.API/Program.cs` inside `builder.Services.AddControllers().AddJsonOptions(o => …)`. Add `o.JsonSerializerOptions.Converters.Add(new DashedLowercaseEnumConverter<BudgetType>()); …` for each of `BudgetType`, `ProjectStatus`, `TaskStatus`, `TaskType`. **Single edit to `Program.cs`** — do not split across tasks.

### Domain primitives — tests (parallel with each other; depend on T004–T008)

- [ ] T011 [P] Create `tests/TrackFlow.Domain.Tests/ValueObjects/BudgetTests.cs`. Cover: constructor rejects `Amount <= 0` (via `Hours(0)` and `Money(-1)`); `Hours(8)` produces `Type == Time, Amount == 8m`; `Money(150)` produces `Type == Money, Amount == 150m`; equality (record-style value equality).
- [ ] T012 [P] Create `tests/TrackFlow.Domain.Tests/Projects/ProjectStatusTests.cs`. Cover `FromWire("active") == Active`, `FromWire("on-hold") == OnHold`, `ToWire(Archived) == "archived"`, all 4 round-trips, and case-insensitive parse acceptance.
- [ ] T013 [P] Create `tests/TrackFlow.Domain.Tests/Projects/TaskStatusTests.cs`. Cover the same matrix for `TaskStatus` (3 members, dashed `"in-progress"`).
- [ ] T014 [P] Create `tests/TrackFlow.Domain.Tests/Projects/TaskTypeTests.cs`. Cover the same matrix for `TaskType` (2 members).
- [ ] T015 [P] Create `tests/TrackFlow.Domain.Tests/ValueObjects/BudgetTypeTests.cs`. Cover the 2 members + round-trips.

### Domain — new entities (block on T004–T008 for enums/Budget being available)

- [ ] T016 Create entity `Client` at `src/TrackFlow.Domain/Clients/Client.cs` per [`data-model.md`](./data-model.md) §2.1. Sealed class. Fields exactly as specified: `Id, UserId, Name, Industry, Email, Phone?, Website?, Notes, AvatarColor, Timestamps, IsDeleted`. Validate in the private constructor: `Name` 1–120 chars trimmed, `Industry` 1–60 trimmed, `Email` matches a basic regex (FluentValidation handles full email validation in Application; the Domain just rejects null/empty/over-length), `Website` when non-empty parseable by `Uri.TryCreate(value, UriKind.Absolute, out _)`, `AvatarColor` in palette `{"violet","amber","emerald","sky","rose","slate"}`. Behavior methods exactly as specified: `static Client Create(...)`, `Rename(string newName, IClock clock)`, `UpdateContact(string? email, string? phone, string? website, string? notes, IClock clock)`, `SoftDelete(IClock clock)`. Every mutator bumps `Timestamps = Timestamps.WithUpdated(clock.UtcNow)`.
- [ ] T017 Create entity `UserPreferences` at `src/TrackFlow.Domain/Preferences/UserPreferences.cs` per [`data-model.md`](./data-model.md) §2.4. Sealed class with `Guid UserId` as the primary key (no separate `Id`). Fields: `UserId, LastSelectedClientId?, Timestamps, IsDeleted`. Methods: `static UserPreferences ForUser(Guid userId, IClock clock)` (sets `LastSelectedClientId = null`), `SetLastSelectedClient(Guid? clientId, IClock clock)`. Validate `UserId != Guid.Empty`.

### Domain — extend Project and ProjectTask (sequential — same files)

- [ ] T018 Extend `src/TrackFlow.Domain/Projects/Project.cs` per [`data-model.md`](./data-model.md) §2.2. **Add** properties: `ClientId (Guid)`, `Description (string, default "")`, `Status (ProjectStatus, default Active)`, `Budget (Budget)`, `StartDate (DateOnly)`, `Deadline (DateOnly)`, `TeamMembers (IReadOnlyList<string>)` backed by `private readonly List<string> _teamMembers`, `ColorAccent (string)`. **Rename** existing `Color` → `ColorAccent`; **rename** `DefaultHourlyRate` → `HourlyRate` (both `Money?`). Update `Create(...)` signature and re-validate every invariant. Add behavior: `UpdateDescription`, `SetStatus`, `ChangeBudget`, `UpdateRate`, `Reschedule(DateOnly newStart, DateOnly newDeadline, IClock)`, `IReadOnlyList<Guid> SetTeamMembers(IEnumerable<string> newMembers, IEnumerable<ProjectTask> currentTasks, IClock)` (returns reconciled task IDs per R-013), `AddTeamMember`, `Recolor`. Preserve existing `Rename` and `SoftDelete`. Keep `sealed`.
- [ ] T019 Extend `src/TrackFlow.Domain/Projects/ProjectTask.cs` per [`data-model.md`](./data-model.md) §2.3. **Add** properties: `Type (TaskType, default Category)`, `Status (TaskStatus, default Open)`, `Assignee (string?)`, `EstimatedHours (decimal?)`, `DueDate (DateOnly?)`. Add behavior: `SetType`, `SetStatus` (accepts any → any per Q2 / FR-021), `Assign(string? memberName, IEnumerable<string> parentTeam, IClock)` (throws `DomainException` when `memberName != null && !parentTeam.Contains(memberName)` — case-sensitive per FR-024), `SetEstimate`, `SetDueDate`. Preserve existing `Rename`, `SetBillable`, `SoftDelete`. Update `Create(...)` to take new params and re-validate.

### Domain — entity tests (parallel; one per file)

- [ ] T020 [P] Create `tests/TrackFlow.Domain.Tests/Clients/ClientTests.cs`. Cover: `Create` happy path + each invariant violation (empty name, name > 120, empty industry, bad email, malformed website, palette miss); `Rename` re-validates and bumps `UpdatedAt`; `UpdateContact` is per-field nullable update (passing `null` for a field leaves it unchanged); `SoftDelete` is idempotent; `Notes` defaults to `""` when null/whitespace input.
- [ ] T021 [P] Create `tests/TrackFlow.Domain.Tests/Projects/ProjectExtensionTests.cs`. Cover (one fact/theory per behavior): `Create` validates `Deadline >= StartDate`, `Budget.Amount > 0`, `HourlyRate?.Amount >= 0`, `TeamMembers` rejects duplicates and nulls; `Reschedule` re-validates the date invariant; `SetStatus` accepts all 4 values; `ChangeBudget` replaces the VO (no mutation); `SetTeamMembers` returns the IDs of tasks whose `Assignee` is in the removed set (use 3 tasks: one with assignee Sarah, one Marcus, one null; remove Sarah → expected list contains only Sarah's task ID); `Recolor` validates palette membership; `AddTeamMember` rejects duplicates.
- [ ] T022 [P] Create `tests/TrackFlow.Domain.Tests/Projects/ProjectTaskExtensionTests.cs`. Cover: `SetStatus` accepts every directed pair (6 cases — `open↔in-progress`, `open↔done`, `in-progress↔done`); `Assign(null, …)` always succeeds; `Assign("Sarah", ["Marcus"])` throws `DomainException`; `Assign("Sarah", ["Sarah", "Marcus"])` succeeds; `SetEstimate` rejects negative; `SetEstimate(null)` is valid.
- [ ] T023 [P] Create `tests/TrackFlow.Domain.Tests/Projects/ColorAccentRotationTests.cs`. **Note**: the rotation logic lives in the Application layer (`IColorAccentAllocator`), but a pure helper `ColorAccentRotation.NextAvailable(IReadOnlyList<string> existingForClient)` can live in `src/TrackFlow.Domain/Projects/ColorAccentRotation.cs` (a pure function — no DB access — so the Domain stays self-contained). Tests cover: with `existing = []` → returns `"violet"`; with all 6 colors → round-robin fallback by `existing.Count % 6` per R-017; deterministic given the fixed palette order `[violet, amber, emerald, sky, rose, slate]`.

### Domain — abstractions (interfaces; depend on T016, T017, T018, T019)

- [ ] T024 [P] Create `src/TrackFlow.Domain/Abstractions/IClientRepository.cs`. Methods: `Task<Client?> GetById(Guid clientId, Guid ownerUserId, CancellationToken ct)`, `Task<bool> NameExistsForUser(Guid ownerUserId, string trimmedNameCaseFolded, Guid? excludeClientId, CancellationToken ct)`, `Task Add(Client client, CancellationToken ct)`, `Task SaveChanges(CancellationToken ct)`. (Listing queries live as separate `*Query` interfaces in Infrastructure to keep projections out of the repository — see T030.)
- [ ] T025 [P] Create `src/TrackFlow.Domain/Abstractions/IUserPreferencesRepository.cs`. Methods: `Task<UserPreferences?> GetByUserId(Guid userId, CancellationToken ct)`, `Task Add(UserPreferences prefs, CancellationToken ct)`, `Task SaveChanges(CancellationToken ct)`.
- [ ] T026 Extend `src/TrackFlow.Domain/Abstractions/IProjectRepository.cs` (existing from Spec 002). Add: `Task<Project?> GetByIdWithTasks(Guid projectId, Guid ownerUserId, CancellationToken ct)`, `Task<bool> NameExistsForClient(Guid clientId, string trimmedNameCaseFolded, Guid? excludeProjectId, CancellationToken ct)`, `Task<bool> HasAnyTimeEntries(Guid projectId, CancellationToken ct)` (used by FR-011 to gate `startDate` edits). Keep existing methods.
- [ ] T027 Extend `src/TrackFlow.Domain/Abstractions/IProjectTaskRepository.cs` (existing from Spec 002). Add: `Task<bool> NameExistsForProject(Guid projectId, string trimmedNameCaseFolded, Guid? excludeTaskId, CancellationToken ct)`, `Task<IReadOnlyList<ProjectTask>> ListByProjectIds(IEnumerable<Guid> projectIds, CancellationToken ct)` (used by `SetTeamMembers` reconciliation).

### Infrastructure — EF Core configurations (parallel for different files)

- [ ] T028 [P] Create `src/TrackFlow.Infrastructure/Persistence/Configurations/ClientConfiguration.cs` per [`data-model.md`](./data-model.md) §5 (Clients table). PK `Id`. FK `UserId → AspNetUsers.Id`. Computed persisted column `NameLower AS LOWER(LTRIM(RTRIM(Name))) PERSISTED`. Owned `Timestamps`. Unique filtered index `UX_Clients_User_NameCi(UserId, NameLower) WHERE IsDeleted = 0`. Regular filtered index `IX_Clients_User_Name(UserId, Name) WHERE IsDeleted = 0`. Use `entity.HasIndex(...).HasFilter("[IsDeleted] = 0")`.
- [ ] T029 [P] Extend `src/TrackFlow.Infrastructure/Persistence/Configurations/ProjectConfiguration.cs`. Add: `ClientId` FK to `Clients.Id` (`HasForeignKey(p => p.ClientId)`, `OnDelete(Restrict)`); owned `Budget` with table-splitting columns `BudgetType varchar(8)` + `BudgetAmount decimal(18,4)` with check constraint `BudgetAmount > 0`; `Description nvarchar(2000) NOT NULL DEFAULT ''`; `Status varchar(16) NOT NULL DEFAULT 'active'` stored as the wire string (use a value converter `v => v.ToWire(), v => ProjectStatus.FromWire(v)`); `StartDate date NOT NULL`, `Deadline date NOT NULL` with check `Deadline >= StartDate`; `TeamMembers` as a value-converted `List<string>` stored in `TeamMembersJson nvarchar(max) NOT NULL DEFAULT '[]'` (use `JsonSerializer.Serialize/Deserialize`); rename `Color` → `ColorAccent` (`Property(p => p.ColorAccent).HasColumnName("ColorAccent")`); rename owned `HourlyRate` column pair from `DefaultHourlyRate*` → `HourlyRate*`. Add composite index `IX_Projects_Client_Status_Deadline(ClientId, Status, Deadline) WHERE IsDeleted = 0`. Narrow `Name` to `nvarchar(120)`.
- [ ] T030 [P] Extend `src/TrackFlow.Infrastructure/Persistence/Configurations/ProjectTaskConfiguration.cs`. Add: `Type` and `Status` as value-converted `varchar(16)` with defaults `'category'` and `'open'`; `Assignee nvarchar(120) NULL`; `EstimatedHours decimal(9,2) NULL` with check constraint `EstimatedHours IS NULL OR EstimatedHours >= 0`; `DueDate date NULL`. Narrow `Name` to `nvarchar(120)`.
- [ ] T031 [P] Create `src/TrackFlow.Infrastructure/Persistence/Configurations/UserPreferencesConfiguration.cs` per [`data-model.md`](./data-model.md) §5 (UserPreferences table). PK `UserId`. FK `UserId → AspNetUsers.Id`, FK `LastSelectedClientId → Clients.Id` with `OnDelete(SetNull)`. Owned `Timestamps`.

### Infrastructure — DbContext + Migration (sequential)

- [ ] T032 Edit `src/TrackFlow.Infrastructure/Persistence/ApplicationDbContext.cs`. Add `public DbSet<Client> Clients => Set<Client>();` and `public DbSet<UserPreferences> UserPreferences => Set<UserPreferences>();`. Apply the new configurations in `OnModelCreating` (the existing `modelBuilder.ApplyConfigurationsFromAssembly` call should pick them up automatically — verify).
- [ ] T033 Generate the migration: `dotnet ef migrations add 20260518_AddClientsAndProjectsExtensions --project src/TrackFlow.Infrastructure --startup-project src/TrackFlow.API --output-dir Persistence/Migrations`. Then **edit** the generated `Up()` to insert the R-003 backfill SQL between the nullable-`ClientId` add and the `NOT NULL` finalize, per the exact SQL block in [`research.md`](./research.md) R-003 (the `INSERT INTO Clients … SELECT DISTINCT UserId FROM Projects` + `UPDATE P SET P.ClientId = C.Id`). Add `migrationBuilder.Sql(@"...")` calls. **Read the generated `Up()` carefully**: EF may emit the column adds in any order. Re-order if needed so the sequence is: create Clients → add Projects.ClientId NULL → backfill SQL → add other Projects columns → rename Color/DefaultHourlyRate → ALTER ClientId NOT NULL + FK → extend ProjectTasks → create UserPreferences. Mirror in `Down()`.
- [ ] T034 Apply the migration to your dev DB: `dotnet ef database update --project src/TrackFlow.Infrastructure --startup-project src/TrackFlow.API`. Verify the schema with a quick `sqlcmd -Q "SELECT name FROM sys.tables WHERE name IN ('Clients','UserPreferences')"` — both must appear. Run `dotnet test tests/TrackFlow.Domain.Tests` — green expected.

### Infrastructure — repositories (foundational shells; full query logic comes per-story)

- [ ] T035 [P] Create `src/TrackFlow.Infrastructure/Clients/ClientRepository.cs` implementing `IClientRepository`. Constructor takes `ApplicationDbContext`. Implement `GetById` (`db.Clients.Where(c => c.Id == clientId && c.UserId == ownerUserId && !c.IsDeleted).FirstOrDefaultAsync(ct)`), `NameExistsForUser` (use `EF.Functions.Collate(c.Name, "Latin1_General_CI_AS")` per R-018; exclude the `excludeClientId` when not null), `Add`, `SaveChanges`. Pure entity load/save — no DTO mapping.
- [ ] T036 [P] Create `src/TrackFlow.Infrastructure/Preferences/UserPreferencesRepository.cs` implementing `IUserPreferencesRepository`. Constructor takes `ApplicationDbContext`. Implement the three methods. `GetByUserId` returns the entity (or `null`).
- [ ] T037 Extend `src/TrackFlow.Infrastructure/Projects/ProjectRepository.cs` to implement the new `IProjectRepository` methods from T026. `GetByIdWithTasks` uses `.Include(p => p.Tasks)`. `NameExistsForClient` uses the same case-insensitive collation pattern as T035. `HasAnyTimeEntries` does a `db.TimeEntries.AnyAsync(t => t.ProjectId == projectId && !t.IsDeleted, ct)`.
- [ ] T038 Extend `src/TrackFlow.Infrastructure/Projects/ProjectTaskRepository.cs` to implement the new `IProjectTaskRepository` methods from T027.

### Application — DI registration (sequential; one edit per file)

- [ ] T039 Edit `src/TrackFlow.Application/Extensions/ServiceCollectionExtensions.cs` (`AddApplicationServices` method). Register every new service interface listed in [`plan.md`](./plan.md) §Project Structure / Application layer as **scoped**: `IClientService → ClientService`, `IClientReadModel → ClientReadModel`, `IClientTimeSummaryQuery → ClientTimeSummaryQuery`, `IColorAccentAllocator → ColorAccentAllocator`, `IUserPreferencesService → UserPreferencesService`. (Files themselves are created in later tasks; this DI registration uses the interfaces so it compiles incrementally — register inside `#region Spec003 ProjectsAndClients` blocks if you prefer, but a flat list at the end of the method works fine.)
- [ ] T040 Edit `src/TrackFlow.Infrastructure/Extensions/ServiceCollectionExtensions.cs` (`AddInfrastructureServices` method). Register the new repositories as **scoped**: `IClientRepository → ClientRepository`, `IUserPreferencesRepository → UserPreferencesRepository`, and also register the read-side queries used by `ClientReadModel` and `ClientTimeSummaryQuery` (see T058 and T101): `IClientListItemsQuery → ClientListItemsQuery`, `IClientWithStatsQuery → ClientWithStatsQuery`. The palette singleton `IReadOnlyList<string> ColorPalette` can be registered as a singleton: `services.AddSingleton<IReadOnlyList<string>>(_ => new[]{"violet","amber","emerald","sky","rose","slate"})` — `ColorAccentAllocator` will inject it.

### Frontend — shared infrastructure (parallel; new files)

- [ ] T041 [P] Create `frontend/src/lib/colorAccent.ts`. Export `export const COLOR_ACCENTS = ['violet','amber','emerald','sky','rose','slate'] as const; export type ColorAccent = typeof COLOR_ACCENTS[number]; export function isColorAccent(value: string): value is ColorAccent { return (COLOR_ACCENTS as readonly string[]).includes(value); }`.
- [ ] T042 [P] Create `frontend/src/lib/budgetCompute.ts`. Export pure helpers mirroring the server semantics (used only for optimistic-update rendering — server remains authoritative per FR-050): `export function computeBurnPercent(budget: {type:'time'|'money', amount:number}, loggedHours:number, loggedAmount:number): number` (returns uncapped percentage); `export function burnBarColorClass(burnPercent: number): 'normal'|'warning'|'danger'` (≥100 → danger, ≥80 → warning, else normal); `export function isOverBudget(burnPercent: number): boolean` (`>= 100`).
- [ ] T043 [P] Create `frontend/src/lib/deadlineFormat.ts`. Use `date-fns` (already installed by Spec 002). Export `export function formatDeadline(deadlineYmd: string, todayYmd: string): { label: string, severity: 'normal'|'warning'|'danger' }`: returns `{ label: "Due today", severity: "warning" }` when equal; `{ label: "${n}d overdue", severity: "danger" }` when overdue; `{ label: "${n}d", severity: "normal" }` otherwise. Use `differenceInCalendarDays(parseISO(deadline), parseISO(today))`.
- [ ] T044 [P] Create `frontend/src/api/projectsAndClients/index.ts` as a barrel file (re-exports). Empty for now; subsequent tasks (T060, T076, T086, T103) populate it.

### Frontend — TanStack Query keys + Spec 002 invalidation extension (sequential — same files)

- [ ] T045 Create `frontend/src/hooks/queryKeys.ts`. Define and export the Spec 003 query keys as readonly tuples per R-019: `export const qk = { clients: (search?: string) => ['clients', search ?? ''] as const, client: (clientId: string) => ['client', clientId] as const, clientProjects: (clientId: string, showArchived: boolean) => ['clientProjects', clientId, showArchived] as const, clientTimeSummary: (clientId: string) => ['clientTimeSummary', clientId] as const, userPreferences: () => ['userPreferences'] as const, projectOptions: () => ['projectOptions'] as const };`. If the project already has a query-keys file, **extend it**.
- [ ] T046 Extend Spec 002's `frontend/src/hooks/useTimerMutations.ts` and `frontend/src/hooks/useEntryMutations.ts` (or whatever the existing entry-mutation file is called — check with `grep` for `invalidateQueries`). Add to every existing `onSettled` callback the following invalidations: `queryClient.invalidateQueries({ queryKey: ['clientProjects'] })`, `queryClient.invalidateQueries({ queryKey: ['clientTimeSummary'] })`, `queryClient.invalidateQueries({ queryKey: ['client'] })`. **Do not remove any existing invalidations.** This is the R-019 cross-spec extension.

**Checkpoint**: Phase 2 complete. The schema is migrated, the DI graph compiles, the frontend has its lib + query keys. User stories can now proceed.

---

## Phase 3: User Story 1 — Manage the Client Roster (Priority: P1) 🎯 MVP

**Goal**: A user can create clients, search the list, select a client, see its Overview tab, and inline-edit contact fields. Includes the FR-005 "remember last-selected client" via `UserPreferences`.

**Independent Test**: From an empty DB, the demo steps 1–3 in [`quickstart.md`](./quickstart.md) §6 pass (empty state → create client → search → reload restores selection).

### Application layer — DTOs and validators (parallel)

- [ ] T047 [P] [US1] Create `src/TrackFlow.Application/Clients/DTOs/ClientListItemDto.cs`. Per [`contracts/clients.yaml`](./contracts/clients.yaml) `ClientListItem` schema. Properties (all `init`-only): `Id, Name, Industry, AvatarColor, ActiveProjectCount, TotalProjectCount`.
- [ ] T048 [P] [US1] Create `src/TrackFlow.Application/Clients/DTOs/ClientStatsDto.cs` (the nested `stats` object) with `ProjectCountByStatusDto { Active, OnHold, Completed, Archived }` (`int`) and totals `TotalHours (decimal)`, `TotalAmount (decimal)`.
- [ ] T049 [P] [US1] Create `src/TrackFlow.Application/Clients/DTOs/ClientWithStatsDto.cs`. Per `ClientWithStats` schema in [`contracts/clients.yaml`](./contracts/clients.yaml). Includes nested `ClientStatsDto`.
- [ ] T050 [P] [US1] Create `src/TrackFlow.Application/Clients/DTOs/CreateClientRequest.cs` and `UpdateClientRequest.cs` per the request schemas in [`contracts/clients.yaml`](./contracts/clients.yaml). `CreateClientRequest`: `Name, Industry, Email` required; `Phone, Website, Notes, AvatarColor` optional. `UpdateClientRequest`: all fields optional (use `string?`).
- [ ] T051 [P] [US1] Create `src/TrackFlow.Application/Clients/Validators/CreateClientValidator.cs` using FluentValidation. Rules: `Name NotEmpty().Length(1, 120)`, `Industry NotEmpty().Length(1, 60)`, `Email NotEmpty().EmailAddress().MaximumLength(254)`, `Phone MaximumLength(40)` when present, `Website` when present passes `Uri.TryCreate(value, UriKind.Absolute, …)` (`Must` rule), `Notes MaximumLength(2000)`, `AvatarColor` when present in the palette (`Must(v => v is null || COLOR_ACCENTS.Contains(v))`).
- [ ] T052 [P] [US1] Create `src/TrackFlow.Application/Clients/Validators/UpdateClientValidator.cs`. Same rules as T051 but every field is `When(x => x.Field != null)` because all fields are optional in PATCH.

### Application — service interfaces and implementations (sequential)

- [ ] T053 [US1] Create `src/TrackFlow.Application/Clients/IClientService.cs`. Methods: `Task<ClientWithStatsDto> Create(Guid userId, CreateClientRequest req, CancellationToken ct)`, `Task<ClientWithStatsDto> Update(Guid userId, Guid clientId, UpdateClientRequest req, CancellationToken ct)`, `Task<ClientWithStatsDto?> GetById(Guid userId, Guid clientId, CancellationToken ct)`.
- [ ] T054 [US1] Create `src/TrackFlow.Application/Clients/ClientService.cs` implementing `IClientService`. Constructor injects `IClientRepository`, `IClientWithStatsQuery` (read-model from T058), `IClock`, `IReadOnlyList<string> ColorPalette` (for auto-assigned avatar color). `Create` flow: validate name uniqueness via `IClientRepository.NameExistsForUser`; if exists, throw a typed `DuplicateClientNameException` (create at `src/TrackFlow.Application/Clients/Exceptions/DuplicateClientNameException.cs` — see T055); auto-pick `AvatarColor` from palette if request omits it (use the same rotation logic as `ColorAccentAllocator` over the user's existing clients' avatar colors); call `Client.Create(...)`; `Add` + `SaveChanges`; return `GetById(...)` result. `Update` flow: load via `GetById` (404 if null), check name-collision when `req.Name != null`, call `Rename` / `UpdateContact` on the entity, `SaveChanges`, return projected DTO.
- [ ] T055 [US1] Create `src/TrackFlow.Application/Clients/Exceptions/DuplicateClientNameException.cs`. Simple `public sealed class DuplicateClientNameException : Exception { public DuplicateClientNameException(string name) : base($"Client with name '{name}' already exists for this user.") {} }`. The API layer maps this to `409 ProblemDetails` in a controller-level exception filter (T067).

### Infrastructure — read-side queries (parallel)

- [ ] T056 [P] [US1] Create `src/TrackFlow.Infrastructure/Clients/Queries/IClientListItemsQuery.cs` (interface) and `ClientListItemsQuery.cs` (implementation) at the same paths. The interface exposes `Task<IReadOnlyList<ClientListItemDto>> Run(Guid userId, string? search, CancellationToken ct)`. Implementation **MUST** use a single LINQ projection per [`data-model.md`](./data-model.md) §7 (the `GET /api/v1/clients?search=...` row). Order by `Name` ascending. The interface lives under Application boundary; actually move the interface to `src/TrackFlow.Application/Clients/IClientListItemsQuery.cs` so the Application layer can depend on it; implementation stays in Infrastructure.
- [ ] T057 [P] [US1] Move-or-create `IClientWithStatsQuery` interface at `src/TrackFlow.Application/Clients/IClientWithStatsQuery.cs` exposing `Task<ClientWithStatsDto?> Run(Guid userId, Guid clientId, CancellationToken ct)`. Implementation at `src/TrackFlow.Infrastructure/Clients/Queries/ClientWithStatsQuery.cs`. Use one LINQ projection that joins through `Projects` and `TimeEntries` to compute `stats.projectCountByStatus`, `stats.totalHours`, `stats.totalAmount`. **No materialization before the final `Select`** — Constitution IV. Read [`data-model.md`](./data-model.md) §4.2 for the exact shape.
- [ ] T058 [P] [US1] Application-side read-model facade `src/TrackFlow.Application/Clients/IClientReadModel.cs` and `ClientReadModel.cs`. The `IClientReadModel` interface: `Task<IReadOnlyList<ClientListItemDto>> List(Guid userId, string? search, CancellationToken ct)`, `Task<ClientWithStatsDto?> GetWithStats(Guid userId, Guid clientId, CancellationToken ct)`. The implementation just delegates to `IClientListItemsQuery` and `IClientWithStatsQuery`. The reason for this thin layer: the controller depends on the Application interface, not the Infrastructure detail.

### API layer — controller + tests (sequential at the controller; tests parallel)

- [X] T059 [US1] Create `src/TrackFlow.API/Controllers/ClientsController.cs` (`[ApiController] [Route("api/v1/clients")] [Authorize]`). Inject `IClientService`, `IClientReadModel`. Endpoints exactly per [`contracts/clients.yaml`](./contracts/clients.yaml):
  - `GET /api/v1/clients?search=` → `IClientReadModel.List(currentUserId, search, ct)` → `Ok(list)`.
  - `POST /api/v1/clients` → run validator (return `400 ProblemDetails` on fail); call `IClientService.Create`; return `CreatedAtAction(nameof(GetById), new {id = result.Id}, result)`.
  - `GET /api/v1/clients/{id}` → `IClientReadModel.GetWithStats(...)`; return `404` when null.
  - `PATCH /api/v1/clients/{id}` → run `UpdateClientValidator`; call `IClientService.Update`; return `200 Ok(result)`; map `DuplicateClientNameException` → `409 ProblemDetails`.
  - `GET /api/v1/clients/{id}/time-summary` → stub for now (`501 NotImplemented` or temporary `Ok(new ClientTimeSummaryDto(...))`) — implemented in US4.
  - `currentUserId` is obtained from `User.FindFirstValue(ClaimTypes.NameIdentifier)` parsed as `Guid` (Foundation pattern).
- [X] T060 [US1] Create `src/TrackFlow.API/Filters/ApiExceptionFilter.cs` (or extend if one exists from Foundation). Map: `DuplicateClientNameException → 409 ProblemDetails { type:"https://trackflow/errors/duplicate-name", title:"Already exists", status:409, errors: { name: ["Already exists"] } }`. Map `FluentValidation.ValidationException → 400 ProblemDetails` with `errors[fieldName]` arrays. Register the filter in `Program.cs` (`builder.Services.AddControllers(o => o.Filters.Add<ApiExceptionFilter>())`).

### Application + API — UserPreferences (FR-005 — part of US1)

- [X] T061 [P] [US1] Create `src/TrackFlow.Application/Preferences/DTOs/UserPreferencesDto.cs` with `Guid? LastSelectedClientId`, and `UpdateUserPreferencesRequest.cs` with the same (nullable, explicitly null = clear).
- [X] T062 [P] [US1] Create `src/TrackFlow.Application/Preferences/IUserPreferencesService.cs` and `UserPreferencesService.cs`. Methods: `Task<UserPreferencesDto> Get(Guid userId, CancellationToken ct)` (creates and returns an empty DTO when no row exists — NEVER 404), `Task<UserPreferencesDto> Update(Guid userId, UpdateUserPreferencesRequest req, CancellationToken ct)` (load-or-create, validate `req.LastSelectedClientId` exists and is non-deleted via `IClientRepository.GetById` when non-null, set, save). The `Get` projection joins through `!Client.IsDeleted` so a soft-deleted client appears as `null`.
- [X] T063 [US1] Create `src/TrackFlow.API/Controllers/UserPreferencesController.cs` (`[Route("api/v1/user/preferences")] [Authorize]`). `GET` → `IUserPreferencesService.Get`; `PUT` → validate (`req.LastSelectedClientId` must be a valid GUID format if present; nullable explicitly) → `IUserPreferencesService.Update`; 404 ProblemDetails with `errors.lastSelectedClientId = ["not found"]` when the referenced client doesn't exist.

### Tests — Application + API (parallel within each layer)

- [X] T064 [P] [US1] Create `tests/TrackFlow.Application.Tests/Clients/ClientServiceTests.cs`. Mock `IClientRepository`, `IClientWithStatsQuery`, `IClock`. Cover: `Create` happy path returns DTO; `Create` with colliding name throws `DuplicateClientNameException`; `Create` with no `AvatarColor` in request gets one auto-assigned from the palette; `Update` with no name change skips the uniqueness check; `Update` renaming to a colliding name throws.
- [X] T065 [P] [US1] Create `tests/TrackFlow.Application.Tests/Clients/ClientReadModelTests.cs`. Wire `IClientListItemsQuery` and `IClientWithStatsQuery` mocks to assert delegation and pass-through. Stat aggregation correctness is covered by the integration test (T066).
- [X] T066 [P] [US1] Create `tests/TrackFlow.Application.Tests/Preferences/UserPreferencesServiceTests.cs`. Cover: first `Get` returns empty DTO (no row yet); `Update` with a valid `clientId` calls repo `Add` then `SaveChanges`; second `Update` calls `SaveChanges` only (row already exists); `Update` with a soft-deleted-client GUID is rejected (404-equivalent — the service throws `ClientNotFoundException` which the controller maps).
- [X] T067 [P] [US1] Create `tests/TrackFlow.API.Tests/ProjectsAndClients/ClientsEndpointsTests.cs`. Use `WebApplicationFactory` (existing `TrackFlowApiFactory` from Spec 000). Seed two users via the existing test helper; for **user A**, create client → 201 with Location header + body; create same-name (lowercased) client → 409; GET list with search returns expected subset; GET `/clients/{id}` for **user B** returns 404 (cross-user isolation); PATCH renaming to user A's existing name → 409.
- [X] T068 [P] [US1] Create `tests/TrackFlow.API.Tests/ProjectsAndClients/UserPreferencesEndpointTests.cs`. Cover: first `GET` returns 200 with `{ lastSelectedClientId: null }`; `PUT` with a valid client ID returns 200; subsequent `GET` returns the persisted ID; `PUT` for a non-existent client returns 404 with the right field error; cross-user 401 if no token, 404 cross-user reference.

### Frontend — wire the section page + client list + dialog (sequential due to shared page file)

- [X] T069 [US1] Create `frontend/src/api/projectsAndClients/clients.ts`. Export typed fetchers: `listClients(search?: string)`, `getClient(id: string)`, `createClient(req)`, `updateClient(id, req)`, `getClientTimeSummary(id)` (the time-summary fetcher exists now even though the page tab is wired in US4). Use the existing `apiFetch` helper from Spec 001/002 (`frontend/src/api/client.ts`).
- [X] T070 [US1] Create `frontend/src/api/projectsAndClients/preferences.ts`. Export `getUserPreferences()` and `updateUserPreferences(req)`.
- [X] T071 [P] [US1] Create `frontend/src/hooks/useClients.ts` with `useClients(search?: string)` returning the `useQuery({ queryKey: qk.clients(search), queryFn: () => listClients(search), placeholderData: keepPreviousData })`. Add a 300ms debounce on the `search` argument inside the page (not the hook) so the hook stays a thin TanStack wrapper.
- [X] T072 [P] [US1] Create `frontend/src/hooks/useClient.ts` with `useClient(clientId: string | null)` (`enabled: clientId !== null`) using `qk.client(clientId)`.
- [X] T073 [P] [US1] Create `frontend/src/hooks/useUserPreferences.ts` with `useUserPreferences()` query + a `useUpdateUserPreferences` mutation that invalidates `qk.userPreferences()` on settle.
- [X] T074 [P] [US1] Create `frontend/src/hooks/useClientMutations.ts` with `useCreateClient` and `useUpdateClient`. Both invalidate `qk.clients()` and (for update) `qk.client(updatedId)` on settle. Surface 409 errors as `{ fieldErrors: { name: 'Already exists' } }` to the caller.
- [X] T075 [US1] Create `frontend/src/pages/projects-and-clients/NewClientDialog.tsx`. Use only locked design tokens (Tailwind v4 token classes the Spec 002 modal uses). Fields: `name` (required, 1–120), `industry` (required, 1–60), `email` (required), `phone` (optional), `website` (optional, URL), `notes` (optional). On submit call `useCreateClient`. On 409 show inline `errors.name`. On 400 surface each `errors.<field>` next to its input. Close on success. Accessibility: every input has a `<label htmlFor>`, the dialog has `role="dialog" aria-labelledby aria-modal="true"`, focus is trapped, ESC closes.
- [X] T076 [US1] Create `frontend/src/pages/projects-and-clients/ProjectsAndClientsPage.tsx`. **First iteration — clients only**; later phases add Projects/Tasks/TimeLogged tabs. Wire the locked `<ProjectsAndClients>` component (`product-plan/sections/projects-and-clients/components/`) with: `clients` from `useClients(search)`, `onCreateClient` opens `<NewClientDialog>`, `onUpdateClient` calls `useUpdateClient`. Manage `selectedClientId` state: on mount, read from `useUserPreferences()`; on select, call `useUpdateUserPreferences({ lastSelectedClientId })`. Manage `search` state with `useDeferredValue` or a `useDebouncedValue(search, 300)` custom hook. Render the empty state when `clients.length === 0`. Manage tab state (Overview/Projects/TimeLogged) with `useState`, default Projects.
- [X] T077 [US1] Update `frontend/src/AppRouter.tsx` (or whatever Spec 001 named the route table) to render `ProjectsAndClientsPage` at the existing `/projects-and-clients` route in place of the stub. Delete `frontend/src/pages/sections/ProjectsAndClientsStub.tsx`.

### Frontend tests — US1 (parallel)

- [X] T078 [P] [US1] Create `frontend/src/__tests__/api/projectsAndClients/clients.test.ts`. Mock `fetch` and verify request URLs, methods, and bodies for `listClients`, `createClient`, `updateClient`. Response shape matches the contract (use a sample fixture).
- [X] T079 [P] [US1] Create `frontend/src/__tests__/pages/projects-and-clients/NewClientDialog.test.tsx`. Cover: empty-name shows inline error and does not submit; valid submit fires `onCreate`; 409 response surfaces "Already exists" next to the name field; ESC closes.
- [X] T080 [P] [US1] Create `frontend/src/__tests__/pages/projects-and-clients/ProjectsAndClientsPage.test.tsx` — **US1 slice only**. Cover: empty state renders with "New client" button; selecting a client updates URL and `useUserPreferences` mutation; reload (re-mount) restores the selected client from preferences; search filters the list after the debounce. Use MSW or a mocked `apiFetch`.

**Checkpoint US1**: The user can create clients, search, select, see Overview (stats are zero), inline-edit contact fields, and the selection persists across reload. Demo steps 1–3 of [`quickstart.md`](./quickstart.md) pass.

---

## Phase 4: User Story 2 — Create and Track Projects under a Client (Priority: P1)

**Goal**: With a client selected, the user can create projects, see their cards with burn bar + deadline chip + status badge + team avatars, change status inline, inline-edit fields, and toggle "Show archived" via the URL.

**Independent Test**: Demo steps 4–6 of [`quickstart.md`](./quickstart.md) §6 pass with at least one client created.

### Application — DTOs + validators (parallel)

- [ ] T081 [P] [US2] Create `src/TrackFlow.Application/Projects/DTOs/BudgetDto.cs` (`Type` as the wire string, `Amount` as `decimal`).
- [ ] T082 [P] [US2] Create `src/TrackFlow.Application/Projects/DTOs/HealthIndicatorsDto.cs` per [`data-model.md`](./data-model.md) §8 (`BurnPercent`, `IsOverBudget`, `DaysUntilDeadline`).
- [ ] T083 [P] [US2] Create `src/TrackFlow.Application/Projects/DTOs/ProjectDto.cs` per [`contracts/projects.yaml`](./contracts/projects.yaml) `Project` schema. **Field order matches types.ts.** Use `IReadOnlyList<TaskDto>` for `Tasks`; `TaskDto` may be a forward declaration (file created in US3 T122 — for now, create a minimal `TaskDto` placeholder with the full field list per §4.5 to allow this file to compile).
- [ ] T084 [P] [US2] Create `src/TrackFlow.Application/Projects/DTOs/CreateProjectRequest.cs` and `UpdateProjectRequest.cs` per [`contracts/projects.yaml`](./contracts/projects.yaml). **Important**: `CreateProjectRequest` does NOT have `colorAccent` (Q5 / R-017 — auto-assigned server-side). `UpdateProjectRequest` DOES have `colorAccent` (Recolor affordance).
- [ ] T085 [P] [US2] Create `src/TrackFlow.Application/Projects/Validators/CreateProjectValidator.cs` (FluentValidation). Rules per FR-010 / FR-016: `Name 1–120`, `Description ≤ 2000`, `Budget.Amount > 0`, `Budget.Type` one of (`time`, `money`), `HourlyRate >= 0`, `Deadline >= StartDate`, `TeamMembers` no duplicates / no whitespace. `Status` optional, defaults to `active`. **No `ColorAccent` rule** (field is not present).
- [ ] T086 [P] [US2] Create `src/TrackFlow.Application/Projects/Validators/UpdateProjectValidator.cs`. Same rules as T085 but each rule wrapped in `When(x => x.Field != null)`. Add `ColorAccent` rule: when present, must be in palette.

### Application — ColorAccentAllocator + Project service extensions (sequential within each)

- [X] T087 [US2] Create `src/TrackFlow.Application/Projects/IColorAccentAllocator.cs`: `string Allocate(IReadOnlyList<string> activeColorsUnderClient);`. Implementation `src/TrackFlow.Application/Projects/ColorAccentAllocator.cs` injects `IReadOnlyList<string>` (the palette singleton from T040) and implements R-017: first color in palette order not in `activeColorsUnderClient`; if none available, `palette[activeColorsUnderClient.Count % 6]`.
- [ ] T088 [US2] Extend `src/TrackFlow.Application/Projects/IProjectService.cs` (existing from Spec 002). **Replace** the existing `Create(...)` signature with `Task<ProjectDto> Create(Guid userId, Guid clientId, CreateProjectRequest req, CancellationToken ct)`. **Replace** the existing update method (if any) with `Task<ProjectDto> Update(Guid userId, Guid projectId, UpdateProjectRequest req, CancellationToken ct)`. Keep `SoftDelete` for the Spec 002 endpoint contract. Add: `Task<ProjectDto?> GetById(Guid userId, Guid projectId, CancellationToken ct)`.
- [ ] T089 [US2] Extend `src/TrackFlow.Application/Projects/ProjectService.cs`. Inject `IColorAccentAllocator`, `IClientRepository`. `Create` flow: load `Client` (404 if not owned by user); load existing **active** projects under that client to compute the avoid-list; `colorAccent = _allocator.Allocate(existingActiveColors)`; check name uniqueness within client (`IProjectRepository.NameExistsForClient`); call `Project.Create(...)`; `Add` + `SaveChanges`; return projected DTO via the read-side query (T093). `Update` flow: load aggregate via `GetByIdWithTasks` (404); when `req.StartDate != null`, check `HasAnyTimeEntries` and reject when true (FR-011); when `req.TeamMembers != null`, call `Project.SetTeamMembers(newMembers, tasks, clock)` and capture returned reconciled task IDs (R-013); update other fields via entity methods; `SaveChanges`; return projected DTO. Map `Project.Rename` conflict to a `DuplicateProjectNameException` like T055 (create at `src/TrackFlow.Application/Projects/Exceptions/DuplicateProjectNameException.cs`).

### Infrastructure — read-side query for `Project[]` with health (single key projection)

- [ ] T090 [US2] Create `src/TrackFlow.Application/Projects/IClientProjectsQuery.cs`: `Task<IReadOnlyList<ProjectDto>> Run(Guid userId, Guid clientId, bool showArchived, CancellationToken ct)`.
- [ ] T091 [US2] Create `src/TrackFlow.Infrastructure/Projects/Queries/ClientProjectsQuery.cs` implementing T090. **Single LINQ projection** per [`research.md`](./research.md) R-005 and [`data-model.md`](./data-model.md) §4.3 / §7. Status filter: when `showArchived` is false, `Status ∈ {Active, OnHold}`; when true, include all four. Order: `Status` group then `Deadline` ascending (FR-042) — use a `case`-style ordering on the wire string (`"active"` = 0, `"on-hold"` = 1, `"completed"` = 2, `"archived"` = 3). The correlated subqueries for `LoggedHours`, `LoggedAmount`, `BillableHours` use `db.TimeEntries.Where(...).Sum(...)` — see R-005 for the exact pattern (`EF.Functions.DateDiffSecond(...)`). The nested `Tasks` is `p.Tasks.Where(tk => !tk.IsDeleted).Select(tk => new TaskDto { ... })` — each task's `LoggedHours` is its own correlated subquery. `Health` is computed inside the same `Select` using arithmetic over the computed sums + `p.Budget` + `EF.Functions.DateDiffDay(today, p.Deadline)`. `today` is the user's local-date passed in as a constructor parameter (`DateOnly today`) — the controller computes it from the user's time zone using the same convention Spec 002 established (Spec 002 `time-zone.md`).
- [ ] T092 [US2] Register `IClientProjectsQuery → ClientProjectsQuery` in `AddInfrastructureServices` (T040 file).
- [ ] T093 [US2] Create a single-item helper `Task<ProjectDto?> GetSingle(Guid userId, Guid projectId, CancellationToken ct)` on `IClientProjectsQuery` (extend the interface — one query class is fine for both list and single). The single-item method uses the same projection scoped to `Where(p => p.Id == projectId && p.User_Owns_It_Via_Client && !p.IsDeleted)`.

### Infrastructure — extend the Spec 002 picker projection (R-010)

- [ ] T094 [US2] Edit `src/TrackFlow.Infrastructure/Projects/ProjectRepository.cs` — the existing `GET /api/v1/projects` projection. Add the join to `Clients` and set `client = p.Client.Name`. Add an `includeInactive: bool` parameter to the existing list method; when false (default), filter `Status ∈ {Active, OnHold}`; when true, return all non-deleted regardless of status. Sort by `(p.Client.Name, p.Name)`. **Do not change the `ProjectOptionDto` shape** — `client` field already exists per [`time-tracker-picker.md`](./contracts/time-tracker-picker.md).

### API — controller extensions (sequential)

- [ ] T095 [US2] Extend `src/TrackFlow.API/Controllers/ProjectsController.cs` (existing from Spec 002). **Add** `GET /api/v1/clients/{clientId}/projects?showArchived=` — call `IClientProjectsQuery.Run(userId, clientId, showArchived, ct)`; 404 when the client doesn't exist for the user. **Replace** `POST /api/v1/projects` body shape — accept `CreateProjectRequest` per T084 and route as `POST /api/v1/clients/{clientId}/projects` per [`contracts/projects.yaml`](./contracts/projects.yaml). Map `DuplicateProjectNameException → 409`. **Replace** `PATCH /api/v1/projects/{id}` body shape — accept `UpdateProjectRequest`. Add `?includeInactive=` to the existing `GET /api/v1/projects` picker route. Keep the existing `DELETE /api/v1/projects/{id}` unchanged.

### Tests — Application + API (parallel within each layer)

- [ ] T096 [P] [US2] Create `tests/TrackFlow.Application.Tests/Projects/ProjectServiceExtensionsTests.cs`. Cover: `Create` calls `IColorAccentAllocator.Allocate(...)` with the list of active sibling colors (use a Moq verifier); SetTeamMembers cascade — given a project with 3 tasks (assignees: Sarah, Marcus, null), `Update({teamMembers: ["Marcus"]})` results in `SetTeamMembers` returning `[sarahTaskId]` and the service calling `SaveChanges` only once (single transaction); editing `StartDate` when `HasAnyTimeEntries` is true → throws / returns 400; name uniqueness across client; `Update` of `colorAccent` is accepted.
- [ ] T097 [P] [US2] Create `tests/TrackFlow.Application.Tests/Projects/ColorAccentAllocatorTests.cs`. Cover: empty active list → `"violet"`; existing = `["violet"]` → `"amber"`; all six taken (in any order) → round-robin `palette[count % 6]`.
- [ ] T098 [P] [US2] Create `tests/TrackFlow.Application.Tests/Projects/ProjectPickerProjectionTests.cs`. Use a mocked `IProjectRepository` or extend it with an in-memory test double; or better, run as an integration test (T100) — pick one. Easier here as Application-layer test against a mocked repository that asserts `Status` filter and `client` field are populated.
- [ ] T099 [P] [US2] Create `tests/TrackFlow.API.Tests/ProjectsAndClients/ProjectsEndpointsExtensionsTests.cs`. Cover: `POST /clients/{id}/projects` with valid body → 201; `colorAccent` is present in response (auto-assigned); `POST` with bad budget → 400 with `errors.budget.amount`; `POST` with `deadline < startDate` → 400; `GET /clients/{id}/projects` with `?showArchived=false` returns only Active+OnHold; `?showArchived=true` returns all; `PATCH /projects/{id}` editing `colorAccent` to `"sky"` is reflected; `PATCH` of `startDate` when time entries exist → 400.
- [ ] T100 [P] [US2] Create `tests/TrackFlow.API.Tests/ProjectsAndClients/PickerProjectionEvolutionTests.cs`. Seed a client + 2 projects (Active, Archived); call `GET /api/v1/projects` (no query) → only the Active project, with `client = "ClientName"`; call `GET /api/v1/projects?includeInactive=true` → both projects.

### Frontend — Projects tab wiring (sequential — same files)

- [ ] T101 [US2] Create `frontend/src/api/projectsAndClients/projects.ts`. Exports: `listClientProjects(clientId, showArchived)`, `createProject(clientId, req)`, `updateProject(projectId, patch)` (the patch body supports all `UpdateProjectRequest` fields including `status` and `colorAccent`).
- [ ] T102 [P] [US2] Create `frontend/src/hooks/useClientProjects.ts` (query) and `frontend/src/hooks/useProjectMutations.ts` (mutations). `useClientProjects(clientId, showArchived)` uses `qk.clientProjects`. Mutations invalidate `qk.clientProjects(clientId, *)`, `qk.client(clientId)`, `qk.clients()` (since `activeProjectCount` chip on the client list row changes), and `qk.projectOptions()` (Spec 002 picker — R-019).
- [ ] T103 [US2] Create `frontend/src/pages/projects-and-clients/NewProjectDialog.tsx`. Fields per FR-010 + [`contracts/projects.yaml`](./contracts/projects.yaml) `CreateProjectRequest`. **No colorAccent field** (Q5). Use locked tokens. Validation messages match the server (`errors.budget.amount`, etc.). Submit calls `useCreateProject(clientId)` mutation.
- [ ] T104 [US2] Extend `frontend/src/pages/projects-and-clients/ProjectsAndClientsPage.tsx`. Wire the Projects tab: read `showArchived` from URL (`useSearchParams`); call `useClientProjects(selectedClientId, showArchived)`; pass the projects array into the locked `<ProjectsAndClients>` component (the section component handles `<ProjectCard>` rendering). Wire `onCreateProject` to open `<NewProjectDialog>`. Wire `onUpdateProject` and `onUpdateProjectStatus` to `useProjectMutations`. Wire the "Show archived" toggle to flip the URL param `?showArchived=1` ↔ removing it. The status dropdown (on the project card) calls `useUpdateProject({status: newStatus})` — the locked card component already renders the dropdown; you only need to pass `onUpdateProjectStatus`.

### Frontend tests — US2 (parallel)

- [ ] T105 [P] [US2] Create `frontend/src/__tests__/api/projectsAndClients/projects.test.ts`. Mock `fetch`; verify URLs, method, body for the four fetchers.
- [ ] T106 [P] [US2] Create `frontend/src/__tests__/pages/projects-and-clients/NewProjectDialog.test.tsx`. Cover: budget amount = 0 → inline error; deadline before start → inline error; happy submit fires mutation. **No colorAccent UI in the dialog** — verify it's absent.
- [ ] T107 [P] [US2] Extend `frontend/src/__tests__/pages/projects-and-clients/ProjectsAndClientsPage.test.tsx` (US2 slice). Cover: "Show archived" toggle updates the URL and refetches; selecting a project card status changes the badge and calls the mutation; deadline chip renders with right severity given seeded burn data.

**Checkpoint US2**: A client can have projects with full health indicators. Demo steps 4–6 pass.

---

## Phase 5: User Story 3 — Manage Tasks inside a Project (Priority: P2)

**Goal**: Tasks can be created under a project, status updated inline, assignee constrained to the project's team members, estimated-vs-logged hours rendered.

**Independent Test**: Demo steps 7–8 of [`quickstart.md`](./quickstart.md) §6 pass.

### Application — DTOs + validators (parallel)

- [ ] T108 [P] [US3] Replace the stub `TaskDto` from T083 with the full version at `src/TrackFlow.Application/Projects/DTOs/TaskDto.cs` per [`data-model.md`](./data-model.md) §4.5 and `types.ts`. Fields: `Id, ProjectId, Name, Type, Status, Billable, Assignee, EstimatedHours, LoggedHours, DueDate`.
- [ ] T109 [P] [US3] Create `src/TrackFlow.Application/Projects/DTOs/CreateTaskRequest.cs` and `UpdateTaskRequest.cs` per [`contracts/tasks.yaml`](./contracts/tasks.yaml).
- [ ] T110 [P] [US3] Create `src/TrackFlow.Application/Projects/Validators/CreateTaskValidator.cs`. Rules per FR-020 / FR-024: `Name 1–120`, `Type` in `{category, deliverable}`, `Status` in `{open, in-progress, done}` (defaults to `open`), `EstimatedHours >= 0` when present, `DueDate` parseable when present (range vs `StartDate` is checked in the service — needs `Project` context). `Assignee` length-only here — membership check is server-side in the service (needs the parent project).
- [ ] T111 [P] [US3] Create `src/TrackFlow.Application/Projects/Validators/UpdateTaskValidator.cs` — same rules wrapped in `When`.

### Application — service extensions (sequential)

- [ ] T112 [US3] Extend `src/TrackFlow.Application/Projects/IProjectTaskService.cs`. Replace existing `Create` with `Task<TaskDto> Create(Guid userId, Guid projectId, CreateTaskRequest req, CancellationToken ct)`. Replace existing update with `Task<TaskDto> Update(Guid userId, Guid taskId, UpdateTaskRequest req, CancellationToken ct)`. Keep `SoftDelete` for the Spec 002 endpoint.
- [ ] T113 [US3] Extend `src/TrackFlow.Application/Projects/ProjectTaskService.cs`. `Create`: load parent `Project` (with `TeamMembers`) and validate `assignee ∈ TeamMembers` when non-null (throw `AssigneeNotInTeamException` mapped to `400 errors.assignee`); validate `dueDate >= project.StartDate` when present; check name uniqueness within project; call `ProjectTask.Create(...)`; `Add` + `SaveChanges`; return projected DTO via the project's nested-tasks query (re-use T091's single-item projection for the parent project — pull `tasks[]` from there). `Update`: load aggregate (with parent project for `TeamMembers` + `StartDate`); when `req.Assignee != null`, validate against parent team; when `req.DueDate != null`, validate `>= startDate`; call entity methods (`Rename`, `SetType`, `SetStatus` — Q2 free transitions, `SetBillable`, `Assign(memberName, parentTeam, clock)`, `SetEstimate`, `SetDueDate`); `SaveChanges`; return projected DTO.

### Infrastructure — task repository tweaks

- [ ] T114 [US3] Extend `src/TrackFlow.Infrastructure/Projects/ProjectTaskRepository.cs` if needed to support the `Update` flow's name-uniqueness check (`NameExistsForProject` was added in T038 — verify it's used here).

### API — controller extensions

- [ ] T115 [US3] Extend `src/TrackFlow.API/Controllers/ProjectTasksController.cs`. **Replace** the existing `POST /api/v1/projects/{projectId}/tasks` body shape with `CreateTaskRequest`. **Replace** the existing `PATCH /api/v1/tasks/{id}` body shape with `UpdateTaskRequest`. Map `AssigneeNotInTeamException → 400 ProblemDetails errors.assignee = ["must be in project teamMembers"]`. Keep `DELETE` unchanged.

### Tests (parallel)

- [ ] T116 [P] [US3] Create `tests/TrackFlow.Application.Tests/Projects/ProjectTaskServiceExtensionsTests.cs`. Cover: `Create` with `assignee = "Sarah"` and `project.teamMembers = ["Sarah"]` succeeds; with `["Marcus"]` rejects; `Create` with `dueDate < startDate` rejects; `Update` with `status = "done"` then later `status = "open"` both succeed (Q2 free transitions); `Update` setting `assignee = "Sarah"` for a project that has `teamMembers = ["Marcus"]` rejects.
- [ ] T117 [P] [US3] Create `tests/TrackFlow.API.Tests/ProjectsAndClients/ProjectTasksEndpointsExtensionsTests.cs`. End-to-end happy-path + every 400 branch above + 404 cross-user + 409 name collision.

### Frontend — Task UI (sequential)

- [ ] T118 [US3] Create `frontend/src/api/projectsAndClients/tasks.ts`. Exports: `createTask(projectId, req)`, `updateTask(taskId, patch)`.
- [ ] T119 [P] [US3] Create `frontend/src/hooks/useTaskMutations.ts`. Mutations invalidate the parent project's `qk.clientProjects(clientId, *)` and `qk.projectOptions()` (R-019).
- [ ] T120 [US3] Create `frontend/src/pages/projects-and-clients/NewTaskDialog.tsx`. Props receive the parent project so the `assignee` dropdown lists `project.teamMembers + "(unassigned)"`. Fields per FR-020. Validate `estimatedHours >= 0` inline. Submit calls `useCreateTask(projectId)`. Surface server 400 errors per-field.
- [ ] T121 [US3] Extend `frontend/src/pages/projects-and-clients/ProjectsAndClientsPage.tsx` to wire `onCreateTask` (opens `<NewTaskDialog>` with the right parent project context) and `onUpdateTask` (calls `useTaskMutations`). The locked `<TaskRow>` component handles inline status / assignee edits — those callbacks flow into the mutation.

### Frontend tests — US3 (parallel)

- [ ] T122 [P] [US3] Create `frontend/src/__tests__/api/projectsAndClients/tasks.test.ts`.
- [ ] T123 [P] [US3] Create `frontend/src/__tests__/pages/projects-and-clients/NewTaskDialog.test.tsx`. Cover: assignee dropdown lists exactly the parent project's team + "(unassigned)"; submitting with a removed member is impossible because the dropdown excludes it (rendering check); estimated hours `-1` shows inline error.

**Checkpoint US3**: Tasks are fully manageable. Demo steps 7–8 pass.

---

## Phase 6: User Story 5 — Pick Real Projects and Tasks from the Time Tracker (Priority: P1)

**Goal**: Spec 002's picker now lists real projects grouped by client, and time entries against them update the burn bars live.

**Independent Test**: Demo step 9 + step 10 of [`quickstart.md`](./quickstart.md) §6 pass.

> Implementation note: most of the wire-level work was done in Phase 4 (T094 — picker projection populates `client` + `?includeInactive=true`) and Phase 2 (T046 — Spec 002 mutations invalidate Spec 003 keys). This phase is primarily testing + the picker UX polish.

- [ ] T124 [US5] Verify the picker UX: navigate to Time Tracker; open the project picker; visually confirm projects appear grouped by client (the locked component does this when `client` is non-null per [`time-tracker-picker.md`](./contracts/time-tracker-picker.md)). If the locked component does NOT auto-group, file a `[T###-followup]` note — do NOT modify `product-plan/`.
- [ ] T125 [US5] Open `frontend/src/api/timeTracker/projects.ts` (Spec 002 file). Add `includeInactive?: boolean` query parameter to `listProjects`. Default `false`. When the Projects & Clients section's "Show archived" toggle is on AND the user navigates to Time Tracker, the timer-panel's project query should pass `includeInactive: true` — wire this by deriving the flag from the same `?showArchived` URL param (read via `useSearchParams` at the timer panel level), OR add a separate `?includeInactive` URL param on the Time Tracker route. **Pick the simplest option** and document the choice in a one-line code comment.
- [ ] T126 [US5] Verify the cross-spec mutation invalidations from T046 fire correctly: in `frontend/src/__tests__/hooks/useTimerMutations.test.ts` (existing Spec 002 file), extend the test to assert that after a `stopTimer` mutation succeeds, the `queryClient.invalidateQueries` calls include `['clientProjects']`, `['clientTimeSummary']`, and `['client']` in addition to the existing Spec 002 keys. If the file doesn't exist, create it; otherwise extend.
- [ ] T127 [US5] Create `tests/TrackFlow.API.Tests/ProjectsAndClients/EndToEndFeedbackLoopTests.cs`. Seed: 1 user, 1 client, 1 project (`Active`, budget=`{money, 1000}`, `hourlyRate=120`), 1 task. POST a time entry against the project+task with `durationSeconds=3600` (1h) billable. Then GET `/api/v1/clients/{clientId}/projects?showArchived=false` and assert: `projects[0].loggedHours == 1.0`, `loggedAmount == 120.0`, `billableHours == 1.0`, `health.burnPercent == 12.0`, `tasks[0].loggedHours == 1.0`. Then GET `/api/v1/clients/{clientId}/time-summary` and assert `byProject[0].hours == 1.0, amount == 120.0`. This is the FR-032 / SC-005 end-to-end correctness gate.

**Checkpoint US5**: Time Tracker picker and feedback loop work end-to-end. Demo steps 9–10 pass.

---

## Phase 7: User Story 4 — See Time Logged per Project on the Client (Priority: P2)

**Goal**: The Time Logged tab on the Client Detail panel shows per-project breakdown + summary.

**Independent Test**: Demo step 11 of [`quickstart.md`](./quickstart.md) §6 passes.

### Application — read-side query

- [ ] T128 [US4] Create `src/TrackFlow.Application/Clients/IClientTimeSummaryQuery.cs`: `Task<ClientTimeSummaryDto?> Run(Guid userId, Guid clientId, CancellationToken ct)`.
- [ ] T129 [US4] Create `src/TrackFlow.Application/Clients/DTOs/ProjectTimeSummaryEntryDto.cs` (`ProjectId, ProjectName, Hours, Amount, BillableHours, NonBillableHours`) and `ClientTimeSummaryDto.cs` (`TotalHours, BillableHours, NonBillableHours, TotalAmount, ByProject: IReadOnlyList<ProjectTimeSummaryEntryDto>`).
- [ ] T130 [US4] Create `src/TrackFlow.Infrastructure/Clients/Queries/ClientTimeSummaryQuery.cs` implementing T128. Use the grouped LINQ projection per [`data-model.md`](./data-model.md) §4.4 — `GroupBy(t => new { t.ProjectId, t.Project.Name }).Select(g => new ProjectTimeSummaryEntryDto { ... })`. The summary header (`totalHours`, etc.) is computed in-memory from the materialized per-project rows (allowed per Constitution IV — this is summarization of already-projected DTOs, not entity-to-DTO mapping). Returns `null` when the client doesn't exist or isn't owned by the user.
- [ ] T131 [US4] Register `IClientTimeSummaryQuery → ClientTimeSummaryQuery` in `AddInfrastructureServices` (T040 file).
- [ ] T132 [US4] Replace the stub `GET /api/v1/clients/{id}/time-summary` in `ClientsController.cs` (T059) with a real implementation calling `IClientTimeSummaryQuery.Run(...)`. 404 when the result is `null`.

### Tests (parallel)

- [ ] T133 [P] [US4] Create `tests/TrackFlow.Application.Tests/Clients/ClientTimeSummaryQueryTests.cs`. Hand-craft an in-memory test double or use a real test DbContext (existing Spec 002 fixture). Seed 2 projects, 4 time entries with known durations/rates/billable flags; assert per-project rows and summary totals against the hand-computed truth.
- [ ] T134 [P] [US4] Create `tests/TrackFlow.API.Tests/ProjectsAndClients/ClientTimeSummaryEndpointTests.cs`. End-to-end happy path; 404 for non-existent client; cross-user 404.

### Frontend — Time Logged tab

- [ ] T135 [P] [US4] Create `frontend/src/hooks/useClientTimeSummary.ts` using `qk.clientTimeSummary(clientId)`.
- [ ] T136 [US4] Extend `frontend/src/pages/projects-and-clients/ProjectsAndClientsPage.tsx` Time Logged tab: when active and `selectedClientId` is set, render via the locked section component (it already has a `<TimeLoggedTab>` consumer — pass `useClientTimeSummary(selectedClientId).data` as `timeSummary`). Render the empty state when `data.byProject.length === 0` ("No time logged yet").
- [ ] T137 [P] [US4] Create `frontend/src/__tests__/pages/projects-and-clients/TimeLoggedTab.test.tsx` — verify per-project rows render with the expected totals from a fixture; empty state appears when fixture is empty.

**Checkpoint US4**: All three tabs (Overview, Projects, Time Logged) are fully functional. Demo step 11 passes.

---

## Phase 8: Polish & Cross-Cutting Concerns

**Purpose**: Spec-wide quality bars and the demo gate.

### Cross-cutting tests (parallel)

- [ ] T138 [P] Create `tests/TrackFlow.API.Tests/ProjectsAndClients/ContractShapeTests.cs`. For each new endpoint (Clients, Projects, Tasks, TimeSummary, UserPreferences), call it with a seeded fixture, parse the JSON response, and assert: every property in the `types.ts` interface is present, no extra properties, type of each property matches (use `JsonElement.ValueKind` checks). The test reads the `types.ts` literal from `product-plan/sections/projects-and-clients/types.ts` and compares structurally — OR hard-codes the expected property names (simpler; just keep this test in sync with `types.ts` manually). Mirror the pattern from Spec 002's `ContractShapeTests`.
- [ ] T139 [P] Create `tests/TrackFlow.API.Tests/ProjectsAndClients/AuthScopeTests.cs`. For every new endpoint: `[Theory]` over `(method, route, hasBody)`; assert `401` without token; assert `404` when the resource belongs to another user. This covers FR-051.
- [ ] T140 [P] Create `tests/TrackFlow.API.Tests/ProjectsAndClients/SoftDeleteCascadeTests.cs`. Cover R-011: soft-delete a client (via direct DbContext to simulate the future trash bin), assert (a) `UserPreferences.LastSelectedClientId` becomes `null` in `GET /api/v1/user/preferences`, (b) the client is absent from `GET /api/v1/clients` and `GET /api/v1/clients/{id}` returns 404, (c) its projects are absent from per-client lists but the Spec 002 picker projection skips them via `!Client.IsDeleted`.

### A11y (parallel — different files)

- [ ] T141 [P] Create `frontend/src/__tests__/a11y/projectsAndClientsScreens.axe.test.tsx`. For each rendered surface (page with empty state, page with seeded data on Projects tab, page with seeded data on Time Logged tab, each of the three dialogs in open state), run `axe(container)` and assert zero serious/critical violations. Run at BOTH viewport widths: 1280 px (default) and 360 px (mobile via `Object.defineProperty(window, 'innerWidth', { configurable: true, value: 360 })` + a `window.dispatchEvent(new Event('resize'))`). This satisfies FR-053 / FR-054 / SC-006.

### Documentation + memory updates (sequential — same files)

- [ ] T142 Update `CHANGELOG.md` — add a one-line entry under a `## [Unreleased]` section (or under a new `## [Spec 003] — 2026-05-18`): `- Spec 003 — Projects and Clients: added Client CRUD, extended Project/Task with budget+status+health, wired Time Tracker picker to real data, added Time Logged tab and last-selected-client preference.`
- [ ] T143 Update `ROADMAP.md` — set Spec 003 — Projects and Clients status to **✅ Complete** (the same way Spec 002 was marked).
- [ ] T144 Update memory: edit `C:\Users\Ahmed Desouki\.claude\projects\D--Side-PRJs-TrackFlow\memory\MEMORY.md` to remove the stale Spec 000 "Ready to start Spec 001" pointer if still present, and append (only if non-obvious) a project memory entry recording any Phase 1 learnings discovered during implementation (e.g., a tricky EF Core RenameColumn behavior, a Tailwind v4 token quirk). **Skip this task if no such learning emerged** — memory entries are for surprising-and-durable facts only.

### Final demo + manual QA gate

- [ ] T145 Run the full 12-step demo from [`quickstart.md`](./quickstart.md) §6 on a fresh local DB. Every step must pass. If any step fails, stop and file a `[T###-fix]` follow-up task; do not mark the spec done.
- [ ] T146 Run all test suites one final time:
  - `dotnet test TrackFlow.sln` — green.
  - `cd frontend && npm run test -- --run && npm run test:axe` — green.
- [ ] T147 Open the **PR** for `004-projects-and-clients` → `main`. Title: `Spec 003 — Projects and Clients`. Description: paste the one-line CHANGELOG entry, link to `spec.md`, list the 5 user stories with their independent-test results.

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: T001–T003. No code deps.
- **Foundational (Phase 2)**: T004–T046. **Blocks every user story.**
  - T004–T008 (enums + Budget) can run in parallel.
  - T011–T015 (enum tests) can run in parallel after T004–T008.
  - T016, T017 (new entities) parallel with each other.
  - T018, T019 (extended entities) sequential because they share files.
  - T020–T023 (entity tests) parallel after T016–T019.
  - T024–T027 (abstractions) parallel after T016–T019.
  - T028–T031 (EF configurations) parallel after T024–T027.
  - T032, T033, T034 (DbContext, migration generation, migration apply) strictly sequential.
  - T035–T038 (repositories) parallel after T034.
  - T039, T040 (DI registration) sequential — different files but both reference services created later. Compile in two steps if needed.
  - T041–T044 (frontend lib) parallel.
  - T045, T046 (frontend query keys + Spec 002 invalidation extension) sequential.
- **US1 (Phase 3)**: T047–T080. Starts after Phase 2.
- **US2 (Phase 4)**: T081–T107. Starts after Phase 2; can run in parallel with US1 IF you have two developers. Otherwise sequential after US1.
- **US3 (Phase 5)**: T108–T123. Depends on US2 (the section page is extended in place).
- **US5 (Phase 6)**: T124–T127. Depends on US2 (picker projection populated) AND US3 (tasks exist for the full picker). Most heavy lifting already done in T046 + T094.
- **US4 (Phase 7)**: T128–T137. Depends on US1 (Time Logged tab lives on the client detail panel).
- **Polish (Phase 8)**: T138–T147. Runs after all desired stories complete.

### Within Each Story

- Domain → Application → Infrastructure → API → Frontend.
- Tests ride with their layer.
- Story is **complete** when its checkpoint passes the manual demo step(s) listed at the end of its phase.

### Parallel Opportunities

Maximum parallelism per phase:
- **Phase 2**: T004–T008 (5 tasks), T011–T015 (5 tasks), T024–T027 (4 tasks), T028–T031 (4 tasks), T035–T038 (4 tasks), T041–T044 (4 tasks).
- **Phase 3 (US1)**: T047–T052 (6 tasks), T056–T058 (3 tasks), T064–T068 (5 tests), T071–T074 (4 hooks), T078–T080 (3 frontend tests).
- **Phase 4 (US2)**: T081–T086 (6 tasks), T096–T100 (5 tests), T105–T107 (3 frontend tests).
- **Phase 5 (US3)**: T108–T111 (4 tasks), T116–T117 (2 tests), T122–T123 (2 frontend tests).
- **Phase 7 (US4)**: T133–T134 (2 tests), T135–T137 (3 frontend).
- **Phase 8**: T138–T141 (4 tasks).

---

## Parallel Example: User Story 1

```bash
# After Phase 2 is fully green, fan out US1 backend layers:
T047 [P] [US1] Create ClientListItemDto                  # different file
T048 [P] [US1] Create ClientStatsDto                     # different file
T049 [P] [US1] Create ClientWithStatsDto                 # different file
T050 [P] [US1] Create CreateClientRequest + UpdateClientRequest  # different file
T051 [P] [US1] Create CreateClientValidator              # different file
T052 [P] [US1] Create UpdateClientValidator              # different file

# After T047-T052, fan out the read-side queries:
T056 [P] [US1] IClientListItemsQuery + impl
T057 [P] [US1] IClientWithStatsQuery + impl
T058 [P] [US1] IClientReadModel + impl

# Then the service (T053-T054 sequential because same area), then tests (T064-T068 parallel).
```

---

## Implementation Strategy

### MVP First (US1 only)

1. Complete Phase 1: Setup (T001–T003).
2. Complete Phase 2: Foundational (T004–T046) — **this is the biggest single phase; budget ~30% of the spec's effort here.**
3. Complete Phase 3: US1 (T047–T080).
4. **Stop and validate**: demo steps 1–3 in `quickstart.md` §6. Selecting a client persists across reload (FR-005 is in US1).
5. If shipping the MVP slice, you can stop here — Spec 002's Time Tracker continues to work because the picker projection (T094) is in US2, but US2 isn't a strict precondition for the Spec 002 picker to keep functioning (the picker tolerates `client = null` for any project missing a client — the R-003 migration backfilled a `"Personal"` client for any existing Spec 002 projects so `client` is never null in practice anyway).

### Incremental Delivery

1. MVP (US1 only) → demo client roster.
2. + US2 → demo projects with health.
3. + US3 → demo tasks.
4. + US5 → demo Time Tracker integration (full burn-bar feedback loop).
5. + US4 → demo Time Logged tab.
6. + Polish → ship.

### Parallel Team Strategy (3 developers)

- Dev A: US1 → US4 (Clients + their Time Logged tab — same backend bounded surface).
- Dev B: US2 → US5 (Projects + Time Tracker integration — the project surface owns both).
- Dev C: US3 (Tasks) + Phase 8 polish.

All three start once Phase 2 is green.

---

## Format Validation

Every task in this document follows the required checklist format: `- [ ] T### [P?] [US?] Description with file path`. The Setup, Foundational, and Polish phases use no `[US]` label per the template rule. User-story phases use the matching `[US1]` / `[US2]` / `[US3]` / `[US4]` / `[US5]` label. Every implementation task names exact file paths under `D:\Side_PRJs\TrackFlow\`.

---

## Notes for the implementing model

- When in doubt about a field name or shape, **read `product-plan/sections/projects-and-clients/types.ts`** — it is the locked source of truth (Constitution V).
- When in doubt about an invariant or behavior, **read `data-model.md` §2** for the exact entity signature and method contract.
- When in doubt about a query shape, **read `data-model.md` §7** for the projection sketch and `research.md` R-005 for the correlated subquery pattern.
- When in doubt about the contracts, **read `contracts/<resource>.yaml`** — it's machine-readable OpenAPI.
- **Never edit any file under `product-plan/`** (Constitution VII).
- **Never use the `new` keyword to instantiate a service** (Constitution III — constructor inject through DI).
- **Never map after `.ToListAsync()` / `.FirstOrDefaultAsync()`** for any wire response (Constitution IV — projection at the query level).
- **Commit after every task** with `[T###] short description` (Constitution / Development Workflow).
- If a task is blocked by an unexpected discovery, file a follow-up `[T###-followup]` task at the bottom of this file rather than changing scope mid-task.
