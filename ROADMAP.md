# TrackFlow — Project Roadmap

## Executive Summary

**TrackFlow** is a time tracking and project management application designed for freelancers, agency teams, students, and remote workers. The product helps users track work hours, manage projects and clients, analyze profitability, generate invoices, and manage team attendance.

### Vision

Deliver a scalable, multi-platform productivity suite that begins as a focused web application and grows into a full cross-platform ecosystem (web, mobile, desktop, browser extensions) without compromising architectural integrity.

### Approach

The project is built using **Specification-Driven Development (SDD)** via [spec-kit](https://github.com/github/spec-kit), with Claude Code as the implementation agent. The UI is pre-designed and exported from [Design OS](https://github.com/buildermethods/design-os) and lives in `product-plan/`. The backend is purpose-built using **Onion / Clean Architecture** with .NET 9 and SQL Server.

### Architecture Principles

- **Onion / Clean Architecture** — dependencies point inward toward the Domain
- **SOLID** principles enforced through layered project references
- **Dependency Injection** everywhere, with per-layer registration extensions
- **LINQ Projections** for entity-to-DTO mapping (no AutoMapper, no post-materialization mapping)
- **OOP done right** — rich domain models, encapsulation, value objects
- **Test-Driven** — Domain unit tests, Application tests with mocked interfaces, API integration tests

### Tech Stack

| Layer           | Technology                                           |
| --------------- | ---------------------------------------------------- |
| Frontend        | React 18+, TypeScript, Tailwind CSS v4, lucide-react |
| Fonts           | Space Grotesk, Inter, JetBrains Mono                 |
| Backend Runtime | .NET 9, ASP.NET Core Web API                         |
| Database        | SQL Server with Entity Framework Core                |
| Auth            | ASP.NET Core Identity + JWT                          |
| Validation      | FluentValidation                                     |
| Logging         | Serilog                                              |
| Testing         | xUnit, Moq, FluentAssertions                         |

### Development Workflow

Each spec follows the spec-kit cycle:

1. Create a feature branch
2. Read the constitution and PRD
3. Run `/specify` → review spec
4. Run `/plan` → review plan
5. Run `/tasks` → review tasks
6. Run `/implement` → review each task commit
7. Run tests and manual QA
8. Merge to main

**One task = one commit.** Format: `[T###] short description`

---

## Phase Overview

| Phase                              | Goal                     | Specs        |
| ---------------------------------- | ------------------------ | ------------ |
| **Phase 1 — MVP Foundation**       | Launchable web product   | 7            |
| **Phase 2 — Production Hardening** | Production-ready SaaS    | 4            |
| **Phase 3 — Platform Expansion**   | Multi-platform ecosystem | 4            |
| **Total**                          | Full vision realized     | **15 specs** |

---

## 🟢 Phase 1 — MVP Foundation

**Goal:** Deliver a working web application that freelancers and small teams can use immediately. End of Phase 1 = launchable product.

### Spec 000 — Foundation

**Status:** ☐ Not Started
**Scope:**

- Create .NET solution with 4 projects (Domain, Application, Infrastructure, API)
- Configure EF Core with SQL Server and initial migration
- Configure ASP.NET Core Identity + JWT authentication
- Set up DI container with per-layer extension methods
- Wire up Serilog and FluentValidation
- Create xUnit test projects per layer
- Scaffold React frontend with Design OS tokens and fonts
- Add `.editorconfig` and analyzers to enforce style and SOLID rules

**Source:** Custom — not in Design OS export
**Deliverable:** A clean solution that builds, runs, and connects to SQL Server with a placeholder health endpoint.

---

### Spec 001 — Shell

**Status:** ☐ Not Started
**Scope:**

- Integrate the exported `AppShell`, `MainNav`, and `UserMenu` components
- Set up frontend routing for all 5 sections (stubs only)
- Implement login, register, logout flows
- Wire JWT auth between frontend and backend
- Add protected route guards

**Source:** `product-plan/instructions/incremental/01-shell.md`
**Deliverable:** A user can register, log in, navigate between section stubs, and log out.

---

### Spec 002 — Time Tracker

**Status:** ☐ Not Started
**Scope:**

- Domain entities: `TimeEntry`, `Timer`
- Timer start/stop/pause functionality
- Manual time entry CRUD
- Weekly timesheet view
- Backend API endpoints matching the section's `types.ts`
- LINQ projections for all queries
- Unit and integration tests per `tests.md`

**Source:** `product-plan/instructions/incremental/02-time-tracker.md`
**Deliverable:** Users can start a timer, log time manually, and view their week.

---

### Spec 003 — Projects and Clients

**Status:** ☐ Not Started
**Scope:**

- Domain entities: `Client`, `Project`, `Task`
- Clients CRUD
- Projects CRUD with client association
- Tasks under projects
- Project budget tracking (hours and money)
- Project status (active, on hold, completed, archived)
- Wire time entries to projects and tasks

**Source:** `product-plan/instructions/incremental/03-projects-and-clients.md`
**Deliverable:** Users can manage clients, create projects with budgets, and assign time entries to specific tasks.

---

### Spec 004 — Dashboard

**Status:** ☐ Not Started
**Scope:**

- Aggregated metrics: hours this week, billable percentage, active projects, earnings
- Recent activity feed
- Visual charts (time per project, daily breakdown)
- Efficient aggregate queries using LINQ projections
- Empty states per `tests.md`

**Source:** `product-plan/instructions/incremental/04-dashboard.md`
**Deliverable:** Users see a comprehensive overview of their week and recent activity.

---

### Spec 005 — Reports and Invoices

**Status:** ☐ Not Started
**Scope:**

- Summary, detailed, and weekly report types
- Filters (date range, project, client, team member)
- Export to PDF and CSV
- Hourly rates (user, project, task levels)
- Billable vs non-billable tracking
- Invoice generation from time entries
- Invoice PDF download

**Source:** `product-plan/instructions/incremental/05-reports-and-invoices.md`
**Deliverable:** Users can generate professional reports and invoices, ready to send to clients.

---

### Spec 006 — Team Management

**Status:** ☐ Not Started
**Scope:**

- Team invitation flow
- Roles: Admin, Manager, Member
- Permission system based on roles
- Attendance tracking (clock-in / clock-out)
- Overtime calculation
- Time-off requests with approval workflow
- Team member time-tracking visibility

**Source:** `product-plan/instructions/incremental/06-team-management.md`
**Deliverable:** Teams can collaborate, with admins approving time-off and reviewing team performance.

**✅ End of Phase 1 — Launchable web product.**

---

## 🟡 Phase 2 — Production Hardening

**Goal:** Make TrackFlow ready for paying users and real-world load. End of Phase 2 = production SaaS.

### Spec 007 — Auth Hardening

**Status:** ☐ Not Started
**Scope:**

- Email verification on signup
- Password reset flow
- Two-factor authentication (TOTP)
- Refresh tokens with rotation
- Session management and revocation
- Account lockout after failed attempts
- Auth audit log

**Deliverable:** Enterprise-grade authentication.

---

### Spec 008 — Multi-Tenancy

**Status:** ☐ Not Started
**Scope:**

- Workspace/organization model
- User-to-organization membership with roles
- Per-organization data isolation enforced at the EF Core query level
- Organization invite flows
- Org switcher in the UI
- Billing model placeholder (per-seat)

**Deliverable:** Multiple organizations can coexist with full data isolation.

---

### Spec 009 — Observability

**Status:** ☐ Not Started
**Scope:**

- Health checks (liveness, readiness)
- Structured logging refinement (Serilog enrichers)
- OpenTelemetry instrumentation
- Application Insights or equivalent integration
- Error tracking (Sentry)
- Request tracing across layers
- Performance dashboards

**Deliverable:** Full visibility into production behavior.

---

### Spec 010 — Deployment

**Status:** ☐ Not Started
**Scope:**

- Dockerfile per project
- docker-compose for local development
- GitHub Actions CI/CD pipeline
- Staging and production environments
- Database migration strategy (EF Core migrations on deploy)
- Secrets management
- Rollback procedure

**Deliverable:** Automated deployment to staging and production.

**✅ End of Phase 2 — Production-ready SaaS.**

---

## 🔵 Phase 3 — Platform Expansion

**Goal:** Move from web-only to the full multi-platform vision. End of Phase 3 = TrackFlow ecosystem.

### Spec 011 — Shared Contracts Package

**Status:** ☐ Not Started
**Scope:**

- Extract TypeScript types from `product-plan/data-shapes/` and `sections/*/types.ts` into a publishable npm package
- Versioning strategy (semver)
- Publish to private npm registry or GitHub Packages
- Update web app to consume the package
- Document contract evolution rules

**Deliverable:** A single source of truth for API contracts consumable by any TypeScript client.

---

### Spec 012 — React Native App

**Status:** ☐ Not Started
**Scope:**

- New React Native (Expo) project
- Consume the shared contracts package
- Implement time-tracker section first
- Then projects, then dashboard
- Reuse the existing API as-is (no changes needed if Phase 1 was done right)
- iOS and Android builds

**Deliverable:** Native mobile app for iOS and Android using the same backend as the web app.

---

### Spec 013 — Offline Sync Engine

**Status:** ☐ Not Started
**Scope:**

- SQLite storage on mobile
- Sync engine using `UpdatedAt` timestamps
- Conflict resolution strategy (last-write-wins, with manual override for critical entities)
- Offline action queue
- Sync status UI (online/offline/syncing indicators)
- Background sync on reconnection

**Deliverable:** Users can work offline and sync seamlessly when reconnected.

---

### Spec 014 — Advanced Features

**Status:** ☐ Not Started
**Scope:**

- Idle detection (mobile and browser)
- GPS check-in for field workers (mobile only, opt-in)
- Browser extension MVP (Chrome) for timer control
- Notifications for idle and overtime
- Privacy controls for location data

**Deliverable:** Full TrackFlow vision: web, mobile, desktop, browser, with idle detection and GPS.

**✅ End of Phase 3 — Full vision realized.**

---

## Operating Rules

These rules apply across every spec and every phase:

1. **One spec at a time.** Never start a new spec before the previous one is merged, tested, and demoable.
2. **Always read the constitution first.** Every spec cycle begins with re-reading `memory/constitution.md`.
3. **Always read the PRD when starting a milestone.** Use `@PRD.md` to load product context.
4. **Ask questions before implementing.** Every prompt to Claude ends with "What questions do you have?"
5. **One task = one commit.** Format: `[T###] short description`
6. **Update the constitution when you learn something.** Each phase teaches lessons. Encode them.
7. **Treat the Design OS export as immutable during Phase 1.** UI changes happen in dedicated refinement specs, not mid-milestone.
8. **No skipping ahead.** Future-phase features are out of scope until their spec is reached.
9. **Each spec ends with a working demo.** If you can't show it working, the spec isn't done.
10. **Maintain a `CHANGELOG.md`.** Append one line per spec completed.

---

## Progress Tracking

Update spec status as you go:

- ☐ Not Started
- 🔄 In Progress
- ✅ Complete

When a phase completes, tag the repo: `phase-1-complete`, `phase-2-complete`, `phase-3-complete`.

---

## References

- **spec-kit:** https://github.com/github/spec-kit
- **Design OS:** https://github.com/buildermethods/design-os
- **Constitution:** `memory/constitution.md`
- **Product Requirements:** `PRD.md`
- **Claude Code Instructions:** `CLAUDE.md`
- **UI Handoff Package:** `product-plan/`
