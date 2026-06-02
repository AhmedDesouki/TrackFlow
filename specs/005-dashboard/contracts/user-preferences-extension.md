# Contract Extension — `UserPreferences.DailyHoursGoal`

Spec 003 introduced the `UserPreferences` row and the
`GET / PUT /api/v1/user-preferences` endpoints. Spec 004 (Dashboard) **adds
one field** to that row: `dailyHoursGoal: number` (positive integer, 1–24,
default 8).

This file documents the additive change. Spec 003's
`contracts/user-preferences.yaml` is not modified here — the additive field
is described below, and Spec 003's tests are not invalidated because the
new field is **not required** by any Spec 003 endpoint.

---

## Wire shape change

### GET `/api/v1/user-preferences` — response

Before (Spec 003):

```json
{
  "lastSelectedClientId": "11111111-1111-1111-1111-111111111111",
  "timeZone": "America/New_York"
}
```

After (Spec 004):

```json
{
  "lastSelectedClientId": "11111111-1111-1111-1111-111111111111",
  "timeZone": "America/New_York",
  "dailyHoursGoal": 8
}
```

- `dailyHoursGoal` is **always present** (`NOT NULL DEFAULT 8` on the DB row).
- Range: `1 <= dailyHoursGoal <= 24` (enforced by `CHECK` constraint AND
  `UserPreferences.SetDailyHoursGoal` domain method).

### PUT `/api/v1/user-preferences` — request

**No change in Spec 004.** The existing PUT body remains accepting only
`lastSelectedClientId` (and any other fields Spec 003 already supported).
This spec does **not** expose an editor for `dailyHoursGoal` (per Q1
clarification). A future profile spec may add `dailyHoursGoal` to the PUT
request body.

---

## Frontend invalidation

The `useUserPreferences` hook's TanStack Query cache (`qk.userPreferences()`)
continues to be invalidated on the existing mutations (PUT). The dashboard
endpoint reads `dailyHoursGoal` server-side; no separate fetch is needed
client-side. The dashboard's `useDashboard` query (key `['dashboard']`)
does NOT depend on `qk.userPreferences()` because the value is composed
into the dashboard payload server-side.

---

## Migration

The single migration `20260521_AddDailyHoursGoalAndTimerEvents` does the
column add:

```sql
ALTER TABLE UserPreferences
  ADD DailyHoursGoal int NOT NULL DEFAULT 8;

ALTER TABLE UserPreferences
  ADD CONSTRAINT CK_UserPreferences_DailyHoursGoal
    CHECK (DailyHoursGoal BETWEEN 1 AND 24);
```

Existing rows pick up the DEFAULT 8 at migration time (per R-014).

---

## Test impact

Spec 003's existing `UserPreferences` tests pass unchanged. Spec 004 adds:

- `UserPreferencesGoalTests.cs` (Domain) — validates the 1..24 invariant.
- `DailyHoursGoalMigrationTests.cs` (API) — verifies the CHECK constraint
  rejects 0 and 25 at the DB layer.
- `DashboardEndpointTests.cs` (API) — uses a fixture with
  `dailyHoursGoal = 8` and a fixture with `dailyHoursGoal = 4` to verify
  `goalPercent` math.
