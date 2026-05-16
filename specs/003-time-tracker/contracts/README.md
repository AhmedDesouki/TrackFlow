# Contracts — Spec 002 — Time Tracker

This directory specifies every API surface introduced by Spec 002 — Time Tracker. The contracts are the source of truth for:

- The backend ASP.NET Core controllers in `src/TrackFlow.API/Controllers/`.
- The frontend typed clients in `frontend/src/api/timeTracker/`.
- The `ContractShapeTests` xUnit integration test (SC-011) that fails the build if a response shape drifts from `product-plan/sections/time-tracker/types.ts`.

## Inherited contracts (not re-declared here)

| Concern                       | Source                                              |
| ----------------------------- | --------------------------------------------------- |
| Auth (register, login)        | `specs/001-foundation/contracts/auth.yaml`          |
| Identity (`whoami`)           | `specs/001-foundation/contracts/whoami.yaml`        |
| Health                        | `specs/001-foundation/contracts/health.yaml`        |
| Frontend session storage      | `specs/002-shell/contracts/session-storage.md`      |
| Frontend route table + guard  | `specs/002-shell/contracts/routes.md`               |
| A11y CI gate (WCAG 2.1 AA)    | `specs/002-shell/contracts/a11y-ci.md`              |

This spec MUST NOT silently amend any of the above (Constitution V; spec A-008).

## New contracts (this spec)

| File              | Surface                                                                                       |
| ----------------- | --------------------------------------------------------------------------------------------- |
| `time-entries.yaml` | `GET /api/v1/time-entries` (today / range), `POST`, `PATCH /{id}`, `DELETE /{id}` (soft).   |
| `timer.yaml`      | `GET /api/v1/timer`, `POST /api/v1/timer/start` (idempotent), `POST /api/v1/timer/stop`, `PATCH /api/v1/timer`. |
| `projects.yaml`   | Lightweight `Project` + `ProjectTask` management — Q1 clarification / FR-028a.                |
| `insights.yaml`   | `GET /api/v1/insights/today` (derived day aggregate).                                         |
| `gaps.yaml`       | `GET /api/v1/gaps/today` + `POST /api/v1/gaps/{gapKey}/dismiss` (local-day-scoped).           |
| `timesheet.yaml`  | `GET /api/v1/timesheet`, `PATCH /api/v1/timesheet/cell` (replace-with-single-bucket, Q3).     |
| `time-zone.md`    | Wire-vs-local rules; how `timeZone` query parameters are validated and applied.               |

## Conventions used across every YAML

- **Base path**: `/api/v1` (set by ASP.NET Core via the Foundation `Program.cs` route prefix — unchanged).
- **Authentication**: every operation requires `Authorization: Bearer <accessToken>` per Spec 000. Anonymous calls receive **401 Unauthorized**. Per-user data isolation is asserted by `AuthScopeTests` (FR-032).
- **JSON property naming**: camelCase (default ASP.NET Core JSON serializer, unchanged by this spec). Field names match `types.ts` exactly.
- **Time on the wire**: ISO 8601 with `Z` suffix (UTC). Clients convert to local on display.
- **Money on the wire**: a single `number` (the decimal `Amount`) plus a `currency` field on `InsightsSummary`. Phase 1 currency is always `"USD"` (A-003).
- **Soft-delete**: `DELETE` operations return **204 No Content** and set `IsDeleted = true`; soft-deleted records are never returned by `GET`s.
- **Validation errors**: RFC 7807 `application/problem+json` per Foundation `auth.yaml`. The `errors` map keys are camelCase field names matching the request body.
- **Concurrency**: this spec does NOT use ETags. The "last write wins" model on `TimeEntry` is acceptable for single-user Phase 1; optimistic concurrency tokens are deferred to Spec 008 — Multi-Tenancy.

## Cross-cutting status codes

| Status | When                                                                                                   |
| ------ | ------------------------------------------------------------------------------------------------------ |
| 200    | Successful GET or idempotent POST (e.g., `start` returned an existing timer).                          |
| 201    | Successful POST that created a new resource.                                                           |
| 204    | Successful DELETE or PATCH with no response body.                                                      |
| 400    | Malformed request body or query parameter (e.g., bad `timeZone`, non-numeric `hoursValue`).            |
| 401    | Missing / invalid / expired Bearer token.                                                              |
| 404    | Resource does not exist for the authenticated user (cross-user reads also surface as 404, not 403).    |
| 409    | Conflict — overlap with another non-deleted entry, overlap with the running timer, or confirmation-required on a multi-entry timesheet cell PATCH. |
| 422    | Domain-rule rejection (e.g., stop with zero elapsed seconds, billable without rate).                   |
| 500    | Unhandled server error. Treated as a transport failure by the frontend (FR-015a from Spec 001).        |
