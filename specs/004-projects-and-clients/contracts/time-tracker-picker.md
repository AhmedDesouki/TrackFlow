# Time Tracker Picker — Spec 002 → Spec 003 Evolution

**Authoritative Spec 002 contract**: [`specs/003-time-tracker/contracts/projects.yaml`](../../003-time-tracker/contracts/projects.yaml)

This document records how the **read** side of that contract evolves under Spec 003 — Projects and Clients. The wire shape is **preserved**; behavior is widened. The Spec 002 file remains the canonical OpenAPI for the picker endpoint after this spec lands.

## What Spec 002 said

Spec 002's `GET /api/v1/projects` returns `ProjectOption[]`:

```ts
ProjectOption {
  id: string
  name: string
  client: string | null      // Spec 002 documented this as "always null in Phase 1"
  color: 'violet' | 'amber' | 'emerald' | 'sky' | 'rose' | 'slate'
  defaultRate: number | null
  tasks: { id, name, isBillable }[]
}
```

The Spec 002 plan called out that "Spec 003 will populate `client` when clients exist" as the only anticipated evolution.

## What Spec 003 changes

### Behavior change #1 — `client` is now populated

The LINQ projection in `ProjectRepository.cs` joins `Projects → Clients` and projects `client = p.Client.Name`. The `client` field is now non-null for every project (because `Project.ClientId` is `NOT NULL` after the R-003 migration). The wire shape is unchanged.

### Behavior change #2 — default status filter

The endpoint now filters by `Status ∈ { Active, OnHold }` by default (FR-030). The `Completed` and `Archived` projects are excluded from the picker.

### New query parameter — `?includeInactive=true`

When the section's "Show archived" toggle is on AND the user opens the picker, the page passes `?includeInactive=true` so the picker also lists `Completed` and `Archived` projects. This satisfies the Q3-clarified "API allows entries against any non-deleted project; the picker is the only gate" semantics — the API's write path is unchanged; the read path's default is the gate.

```yaml
parameters:
  - in: query
    name: includeInactive
    required: false
    schema: { type: boolean, default: false }
    description: |
      When true, the response includes Completed and Archived projects in
      addition to Active and OnHold. Default false.
```

### Sort order

Returned list is sorted `(client ASC, name ASC)`. Grouping by client is performed **client-side** in the picker component (the API still returns a flat list).

### Forward-compat note for the timer panel

The Spec 002 timer panel reads `ProjectOption.client` and (if `null`) renders a single ungrouped list. After Spec 003 lands, `client` is always populated; the existing fallback code path stays correct but inactive. No frontend change is required in Spec 002's `TimerPanel` to consume the populated field — the Design OS export already groups by `client` when present.

## What Spec 003 does NOT change

- **`POST /api/v1/projects` and `PATCH /api/v1/projects/{id}` and `POST /api/v1/projects/{projectId}/tasks` and `PATCH /api/v1/tasks/{id}`**: These write paths are **superseded** by Spec 003's extended request shapes (see [`projects.yaml`](./projects.yaml) and [`tasks.yaml`](./tasks.yaml)). The Spec 002 minimal request bodies no longer parse. The migration backfills any in-progress dev data so this is a clean cut-over.
- **`DELETE /api/v1/projects/{id}` and `DELETE /api/v1/tasks/{id}`**: Preserved. Not exposed in Spec 003's UI (schema-level soft-delete only — see R-011).
- **Spec 002's `TimeEntry` write paths**: No change. Per the Q3 clarification, the time-entry write API is status-agnostic — it accepts entries against any non-deleted project regardless of its status.

## Test coverage

- `tests/TrackFlow.Application.Tests/Projects/ProjectPickerProjectionTests.cs` — verifies the new `client` population and the default vs `?includeInactive=true` filter behavior with mocked repository data.
- `tests/TrackFlow.API.Tests/ProjectsAndClients/ProjectsEndpointsExtensionsTests.cs` — verifies the same behavior end-to-end against a real SQL Server.
- `tests/TrackFlow.API.Tests/ProjectsAndClients/ContractShapeTests.cs` — pins the `ProjectOption` wire shape (presence + type of every field) so future changes that drift from `types.ts` fail loudly.
