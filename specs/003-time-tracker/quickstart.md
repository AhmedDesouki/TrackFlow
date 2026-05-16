# Quickstart — Spec 002 — Time Tracker

**Spec**: [spec.md](./spec.md) · **Plan**: [plan.md](./plan.md) · **Research**: [research.md](./research.md) · **Data model**: [data-model.md](./data-model.md)

This is the first-run guide for `/speckit-implement` and the end-of-spec demo
script (SC-015). It assumes Spec 000 — Foundation and Spec 001 — Shell are
already merged and running.

---

## Prerequisites

| Tool                        | Version                                        |
| --------------------------- | ---------------------------------------------- |
| .NET SDK                    | 9.x (matches Foundation `global.json`)         |
| Node.js                     | 22 LTS                                         |
| SQL Server                  | LocalDB or full Developer edition              |
| EF Core CLI                 | `dotnet tool install --global dotnet-ef`        |
| `gcloud`/`kubectl`/etc.     | not required for Phase 1                        |

Verify Foundation + Shell still build and pass:

```powershell
dotnet build TrackFlow.sln
dotnet test
cd frontend; npm test --silent; cd ..
```

---

## 1. Add the EF Core migration

After T-001 / T-002 land the new domain entities and the EF Core
configurations, run from the repo root:

```powershell
dotnet ef migrations add AddTimeTracking `
  --project src\TrackFlow.Infrastructure `
  --startup-project src\TrackFlow.API `
  --output-dir Persistence\Migrations
```

Inspect the generated `*_AddTimeTracking.cs` to confirm it matches
[data-model.md §4](./data-model.md) — five new tables, the unique filtered index
on `ActiveTimers(UserId) WHERE IsActive = 1`, and the supporting indexes.

Apply to the dev database:

```powershell
dotnet ef database update `
  --project src\TrackFlow.Infrastructure `
  --startup-project src\TrackFlow.API
```

---

## 2. Install the new frontend dependencies

```powershell
cd frontend
npm install @tanstack/react-query@^5 date-fns@^3
cd ..
```

Wrap the router in a `<QueryClientProvider>` (T-003) at `frontend/src/main.tsx`
per [research R-014](./research.md#r-014-frontend-cache-strategy-with-tanstack-query).

---

## 3. Run the stack

In two terminals:

```powershell
# Terminal A — backend
dotnet run --project src\TrackFlow.API
```

```powershell
# Terminal B — frontend (Vite dev server)
cd frontend
npm run dev
```

The frontend dev server listens on `http://localhost:5173`. The backend listens
on the Foundation-configured port (default `https://localhost:7159` /
`http://localhost:5159`). Foundation's CORS allow-list already includes the
Vite dev origin; no change required.

---

## 4. End-of-spec demo script (SC-015)

This is the manual demo that closes `/speckit-implement`. Every step exercises a
priority from the spec. Run it against a fresh, signed-in account.

### Step 1 — Sign in (Spec 001 — already shipped)

Navigate to `http://localhost:5173`. Register or sign in. The shell renders;
**Time Tracker** is in the sidebar with the placeholder underneath.

### Step 2 — Create the first project (Q1 — FR-028a)

Click into **Time Tracker**. The timeline shows an empty state with "Add entry"
and the dropdown shows "No projects — create one". Click the create-inline link
to open `ManageProjectsModal`. Create:

- `Acme Corp Rebrand`, color `violet`, default rate `$95/h`
- Tasks: `Wireframing` (billable), `Team Meetings` (non-billable)

### Step 3 — Run a live timer (P1)

Back on the Tracker view, click **Start**. The panel shows the running `HH:MM:SS`
display. Select `Acme Corp Rebrand` / `Wireframing` from the dropdowns. Type a
short description ("Design review notes"). Wait ~10 seconds. Click **Stop**. The
entry appears at the top of the timeline. The insights sidebar shows the new
total + billable + estimated earnings.

### Step 4 — Reload to confirm server-as-truth (P1 / FR-006)

Start a new timer. Reload the browser. The timer resumes with the same elapsed
time still counting (no client-side state). Stop it.

### Step 5 — Manual entry (P2)

Click **Add entry** on the timeline. Fill in a start time 90 minutes ago, an
end time 60 minutes ago, the same project, billable on. Save. Entry inserts in
chronological order. Try saving an overlapping interval — server returns 409
and the form shows the conflict message (FR-011 / SC-004).

### Step 6 — Inline edit + delete (P2)

Click the description field on any entry; type a new value; press Enter. The
row updates in place. Open the row's action menu → Delete → confirm. The
entry disappears from the timeline; insights decrement.

### Step 7 — Gap detection (P3)

The interval between the two entries created in steps 3 and 5 (~30 minutes
apart) should show a gap card if it exceeds 15 minutes. Click **Log this time**
on the gap card. The new entry is created at the gap's bounds; the gap card
disappears.

### Step 8 — Dismiss a gap (P3)

Create another gap (start a timer for a minute, stop, wait, start another
timer 20 minutes later, stop). The new gap card appears. Click the dismiss
control. Reload the page. The card remains dismissed (server-stored, R-009).

### Step 9 — Weekly timesheet (P3)

Click the **Timesheet** tab. The grid renders Mon–Sun with one row per project
+ task pair touched this week. Edit a cell from `1.5` to `2.0` — saves
silently (single-entry replacement, R-012). Edit a cell that has 3 underlying
entries (e.g., after generating a few via timers) from `2.5` to `3.0` —
confirmation dialog appears showing "This will replace 3 entries"; confirm;
cell saves and the timeline view reflects one merged entry.

### Step 10 — A11y gate (SC-013)

```powershell
cd frontend
npm test -- __tests__/a11y
```

All a11y tests pass; zero new WCAG 2.1 AA violations.

### Step 11 — Contract test (SC-011)

```powershell
dotnet test tests\TrackFlow.API.Tests --filter "FullyQualifiedName~ContractShapeTests"
```

Every endpoint's response shape matches `types.ts` exactly.

---

## 5. Useful scripts during implementation

```powershell
# Reset the dev DB to a clean state (drops all data — dev only)
dotnet ef database drop -f --project src\TrackFlow.Infrastructure --startup-project src\TrackFlow.API
dotnet ef database update --project src\TrackFlow.Infrastructure --startup-project src\TrackFlow.API

# Backend tests, filtered to time-tracker
dotnet test --filter "FullyQualifiedName~TimeTracking|FullyQualifiedName~Projects"

# Frontend tests, watch mode
cd frontend
npm test

# A specific axe sweep on the new screens only
npm test -- __tests__/a11y/timeTrackerScreens.axe.test.tsx
```

---

## 6. Sanity checks before merge

- [ ] `dotnet build TrackFlow.sln` succeeds with zero warnings.
- [ ] `dotnet test` is green; no `[Skip]` on any new test.
- [ ] `npm test` is green; the a11y gate has zero new violations.
- [ ] The EF Core migration `AddTimeTracking` applies cleanly to a fresh dev DB and rolls back cleanly with `dotnet ef migrations remove`.
- [ ] `git log --oneline` shows one commit per task, format `[T###] short description` per Constitution Workflow.
- [ ] `CHANGELOG.md` has one new line for Spec 002.
- [ ] The end-of-spec demo (steps 1–11 above) runs end-to-end without manual workaround.
