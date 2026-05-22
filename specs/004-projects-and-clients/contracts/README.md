# Spec 003 — Projects and Clients · API Contracts

These OpenAPI 3.0.3 documents are the **wire contracts** for the section. They are the authoritative source for request/response shapes, alongside `product-plan/sections/projects-and-clients/types.ts` (the locked UI surface). The contracts MUST match `types.ts` exactly (Constitution V); a `ContractShapeTests` integration test enforces this at CI time.

## Index

| File                                       | Surface                                                                                           |
| ------------------------------------------ | ------------------------------------------------------------------------------------------------- |
| [`clients.yaml`](./clients.yaml)           | Client CRUD; per-client Overview stats and Time Logged tab payloads.                              |
| [`projects.yaml`](./projects.yaml)         | Extended Project CRUD; per-client `Project[]` with embedded `tasks[]` and `health{}`.             |
| [`tasks.yaml`](./tasks.yaml)               | Extended Task CRUD; assignee validation against the parent project's `teamMembers`.               |
| [`user-preferences.yaml`](./user-preferences.yaml) | Single-row preferences (last-selected client).                                                  |
| [`time-tracker-picker.md`](./time-tracker-picker.md) | How Spec 002's `GET /api/v1/projects` evolves under this spec (no shape change; semantic only). |

## Upstream contracts that remain authoritative

This spec **does not modify** any of the following surfaces. Their existing contracts continue to govern behavior:

- `specs/001-foundation/contracts/auth.yaml` — registration, login, JWT issuance.
- `specs/002-shell/contracts/session.yaml` — session shape.
- `specs/003-time-tracker/contracts/time-entries.yaml` — time-entry CRUD. Q3 clarification (status-agnostic writes) is a non-change to this contract.
- `specs/003-time-tracker/contracts/timer.yaml` — timer start/stop/update.
- `specs/003-time-tracker/contracts/timesheet.yaml`, `insights.yaml`, `gaps.yaml` — read endpoints.

The only Spec 002 contract that evolves is `specs/003-time-tracker/contracts/projects.yaml` — see [`time-tracker-picker.md`](./time-tracker-picker.md) for the diff (the wire shape is preserved; behavior is widened to populate `client` from a joined `Client.Name` and to honor a new `?includeInactive=true` query parameter).

## Conventions inherited from prior specs

- **Auth**: All endpoints require `Authorization: Bearer <JWT>`. Missing or invalid → `401`.
- **Cross-user isolation** (FR-051): Reading or writing another user's row → `404` (not `403`, to avoid existence-leakage).
- **Validation errors**: `400 Bad Request` with an RFC 7807 `application/problem+json` body. Field-level errors live under `errors.<fieldName>` (Foundation convention).
- **Soft-delete (404 vs 200)**: Reads of soft-deleted rows return `404`. Writes against soft-deleted rows return `404`.
- **Date-only fields** (`startDate`, `deadline`, `dueDate`): Wire format `YYYY-MM-DD`. Time zone N/A — dates carry no time component (R-015).
- **Enum wire serialization**: Dashed-lowercase (`"on-hold"`, `"in-progress"`) per R-016 / `types.ts`.

## Validation surface

The following table cross-references each spec FR to the contract that enforces it:

| FR              | Contract location                                            |
| --------------- | ------------------------------------------------------------ |
| FR-001 — FR-005 | [`clients.yaml`](./clients.yaml)                             |
| FR-010 — FR-017 | [`projects.yaml`](./projects.yaml)                           |
| FR-020 — FR-025 | [`tasks.yaml`](./tasks.yaml)                                 |
| FR-030 — FR-031 | [`time-tracker-picker.md`](./time-tracker-picker.md)         |
| FR-032 — FR-034 | [`projects.yaml`](./projects.yaml) (reads) + Spec 002 write contracts (unchanged) |
| FR-040 — FR-043 | [`clients.yaml`](./clients.yaml) + [`projects.yaml`](./projects.yaml) |
| FR-050 — FR-054 | Cross-cutting; enforced by ContractShapeTests + AuthScopeTests |
