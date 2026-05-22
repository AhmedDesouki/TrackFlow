# Spec 004 — Dashboard — Contracts Index

This folder pins the wire contracts the Dashboard introduces or evolves.

## What's new in this spec

| File | What it pins |
|---|---|
| [dashboard.yaml](./dashboard.yaml) | `GET /api/v1/dashboard?tz={IANA}` — the single aggregate read endpoint. Full `DashboardDto` shape (`activeTimer`, `daySummary`, `weekSummary`, `activeProjects[]`, `recentActivity[]`). |
| [user-preferences-extension.md](./user-preferences-extension.md) | Additive change to the existing `UserPreferences` row: `dailyHoursGoal: number` (1–24, default 8). No change to the PUT body. |

## What's reused from earlier specs

These contracts are **unchanged** by this spec; the dashboard reads them
through the LINQ projections in `TrackFlow.Infrastructure.Dashboard.Queries`.

- Spec 000 — `specs/001-foundation/contracts/auth.yaml` — JWT + identity.
- Spec 001 — `specs/002-shell/contracts/` — protected route, session, a11y CI gate.
- Spec 002 — `specs/003-time-tracker/contracts/` — `Timer`, `TimeEntry`,
  `ProjectOption` (picker). The dashboard reads from `TimeEntries`,
  `ActiveTimer`, and the **new** `TimerEvents` journal (Spec 004) — it does
  not call any Spec 002 endpoint.
- Spec 003 — `specs/004-projects-and-clients/contracts/` — `Client`,
  `Project`, `Task`, `UserPreferences`. The dashboard reads `Project`
  (filtered by `Status = active`), `Client`, and `UserPreferences` directly
  via LINQ projections. The Spec 003 `BudgetDto` is **not** reused — the
  dashboard uses its own `DashboardBudgetDto` (per R-002) to match the
  section's `types.ts` shape exactly.

## What's NOT in this spec's contracts

- No new write endpoints. The dashboard introduces zero new POST / PUT /
  PATCH / DELETE routes.
- No new event-stream / WebSocket / SSE channels.
- No CSV / PDF export of dashboard data (Spec 005).
- No `/activity-log` page route (Spec 005 — surfaced as a toast in this
  spec per Q3).
- No `/invoice` route (Spec 005 — surfaced as a toast in this spec per Q3).

## Contract testing

`DashboardContractShapeTests.cs` (API tests) pins the wire shape of every
`GET /api/v1/dashboard` response field against
`product-plan/sections/dashboard/types.ts`. Adding, removing, or renaming
any field in `DashboardDto` (or its nested DTOs) fails CI.
