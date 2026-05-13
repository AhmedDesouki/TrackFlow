# TrackFlow — Product Requirements & Implementation PRD

## Context

The UI is fully designed and exported in `@product-plan/`.
See `@product-plan/product-overview.md` for the product vision and `@product-plan/README.md` for the export package structure.

This PRD covers what Design OS does **NOT** cover:

- .NET backend API and SQL Server database
- Authentication and authorization
- Frontend-backend wiring
- Business logic
- Testing and deployment

For the full multi-phase plan, see `@ROADMAP.md`.
For non-negotiable architectural rules, see `@memory/constitution.md`.

---

## Product Overview

TrackFlow is a time tracking and project management application designed for freelancers, agency teams, students, and remote workers. It helps users track work hours, manage projects, analyze profitability, and handle invoicing and team attendance.

### Target Users

- **Freelancers** tracking billable hours per client and managing project tasks
- **Agencies and teams** monitoring project budgets, productivity, and payroll
- **Remote workers** logging daily work hours
- **Students** tracking study and project time

---

## Tech Stack

### Frontend (from Design OS — fixed)

- React 18+, TypeScript
- Tailwind CSS v4
- lucide-react (icons)
- Fonts: Space Grotesk, Inter, JetBrains Mono
- Components pre-built in `product-plan/`

### Backend (this PRD's scope)

- .NET 9, ASP.NET Core Web API
- SQL Server with Entity Framework Core
- **LINQ Projections (EF Core)** for entity-to-DTO mapping
- ASP.NET Core Identity + JWT auth
- FluentValidation
- Serilog
- xUnit + Moq + FluentAssertions

---

## Architecture

**Onion / Clean Architecture.** See `@memory/constitution.md` for full rules.

Four projects:

- **TrackFlow.Domain** — entities, value objects, repository interfaces (depends on nothing)
- **TrackFlow.Application** — use cases, DTOs, service interfaces and implementations (depends only on Domain)
- **TrackFlow.Infrastructure** — EF Core, SQL Server, external services (implements Application/Domain interfaces)
- **TrackFlow.API** — controllers, middleware, DI composition root

Dependencies point inward. SOLID throughout. DI for everything. LINQ projections are the single mapping point between persistence and the API contract.

---

## Phase 1 Scope — Implement in this order

### Milestone 00 — Foundation

- Create solution structure (4 projects + test projects)
- Configure DI container with per-layer extension methods
- Configure EF Core + SQL Server + initial migration
- Configure ASP.NET Core Identity + JWT
- Configure Serilog and FluentValidation
- Set up xUnit test projects per layer
- Scaffold React frontend with Design OS tokens and fonts

### Milestones 01–06

For each milestone, the coding agent must:

- Read `@product-plan/instructions/incremental/[NN-name].md`
- Read `@product-plan/sections/[name]/` — README, types.ts, tests.md, sample-data.json, components/
- Define Domain entities and value objects
- Define Application DTOs (matching `types.ts`) and service interfaces
- Implement Application services
- Implement Infrastructure repositories with EF Core, using LINQ projections to map entities directly to DTOs at the query level
- Add API controllers
- Write unit and integration tests
- Wire the exported Design OS components to the real API

**Milestone sequence:**

1. **01-shell** — AppShell + routing + auth integration
2. **02-time-tracker** — Timer, manual entry, timesheets
3. **03-projects-and-clients** — Projects, tasks, clients, budgets
4. **04-dashboard** — Aggregated metrics + activity feed
5. **05-reports-and-invoices** — Reports, billable hours, invoicing
6. **06-team-management** — Attendance, overtime, time-off

---

## Phase 1 Use Cases

- Freelancers tracking billable hours per client
- Agencies monitoring project budgets and payroll
- Remote workers logging daily hours
- Students tracking study and project time

---

## Future Phases — Architectural Awareness Only (DO NOT BUILD)

See `@ROADMAP.md` for the full phase plan. These features must NOT be implemented during Phase 1, but every architectural decision should keep them possible:

- **React Native** mobile apps (iOS, Android) sharing TypeScript types and API contracts with the web app
- **Desktop apps** (Windows, Mac, Linux) — Electron or .NET MAUI
- **Browser extensions** (Chrome, Firefox, Edge)
- **Idle detection** (desktop/mobile)
- **GPS tracking** for field workers
- **Full multi-device data sync** (SQLite on device + sync engine)
- **Advanced analytics** and third-party integrations (QuickBooks, Jira, etc.)
- **Multi-tenancy / workspaces**
- **Enterprise auth** (2FA, refresh tokens, audit log)

### Forward-compatible decisions to make NOW

- API-first: all business logic behind the API, nothing client-side
- Stateless API (JWT, no server sessions)
- DTO shapes consumable by React Native without modification
- Database schema designed for multi-device sync (GUID IDs, `UpdatedAt` timestamps, soft-delete via `IsDeleted` flag)
- Avoid web-only assumptions in business logic
- Plan to extract shared TypeScript types into a package that web and React Native can both consume

---

## Acceptance Criteria for Phase 1

Phase 1 is complete when:

- A user can register, log in, and log out
- A user can start/stop a timer and log time manually
- A user can create clients, projects, and tasks, and assign time to them
- A user can view a dashboard with weekly metrics and activity
- A user can generate reports and invoices
- A team can collaborate with roles, attendance, and time-off approvals
- All sections have passing unit and integration tests
- The application is demoable end-to-end without manual workarounds

---

## Questions for Claude

Before starting any milestone, read:

- `@product-plan/product-overview.md`
- `@product-plan/README.md`
- `@product-plan/data-shapes/overview.ts`
- The specific milestone file in `@product-plan/instructions/incremental/`
- `@memory/constitution.md`
- `@ROADMAP.md`

Then ask:

> "What questions do you have before we begin this milestone?"
