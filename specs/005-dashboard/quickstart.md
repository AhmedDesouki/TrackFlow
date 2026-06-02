# Quickstart — Spec 004 (Dashboard)

> **Prereqs**: Specs 000 / 001 / 002 / 003 are merged and the SQL Server
> database is up-to-date through `20260518_AddClientsAndProjectsExtensions`.

This quickstart proves the dashboard works **end-to-end**. Follow it after
`/speckit-implement` is done. If you can't complete every step, the spec is
not done.

---

## 1. Apply the migration

```pwsh
cd D:\Side_PRJs\TrackFlow
dotnet ef database update --project src\TrackFlow.Infrastructure --startup-project src\TrackFlow.API
```

Expected output:

```text
Applying migration '20260521_AddDailyHoursGoalAndTimerEvents'.
Done.
```

Verify the migration actually landed:

```sql
SELECT TOP 1 DailyHoursGoal FROM UserPreferences;
-- 8

SELECT COUNT(*) FROM TimerEvents;
-- 0

SELECT name, type_desc FROM sys.check_constraints
  WHERE parent_object_id = OBJECT_ID('UserPreferences');
-- CK_UserPreferences_DailyHoursGoal | CHECK_CONSTRAINT
```

---

## 2. Run the backend tests

```pwsh
dotnet test
```

All passes expected. Critically, these new tests must be green:

- `TrackFlow.Domain.Tests`: `TimerEventTests`, `UserPreferencesGoalTests`,
  `LocalCalendarTests`.
- `TrackFlow.Application.Tests`: `DashboardServiceTests`,
  `DaySummaryQueryTests`, `WeekSummaryQueryTests`,
  `ActiveProjectsQueryTests`, `ActivityFeedQueryTests`,
  `ActiveTimerForDashboardProjectionTests`.
- `TrackFlow.API.Tests`: `DashboardEndpointTests`,
  `DashboardAuthScopeTests`, `DashboardContractShapeTests`,
  `TimerEventsJournalTests`, `DailyHoursGoalMigrationTests`.

---

## 3. Start the API + frontend

In one terminal:

```pwsh
dotnet run --project src\TrackFlow.API
```

In another:

```pwsh
cd frontend
npm run dev
```

Open `http://localhost:5173/` and sign in (or register a fresh user). After
sign-in the browser should land on `/dashboard` automatically (FR-081 /
SC-008).

---

## 4. Empty-state walkthrough (SC-007)

With **zero** data (fresh account):

- ✅ Timer Card shows "No active timer" and the primary `Start timer` CTA.
- ✅ Today's Hours = `0.0h`. Billable Hours = `0.0h`. Billable % = `0%`.
  Estimated Earnings = `$0.00`.
- ✅ Weekly Chart renders 7 flat bars; today's bar carries the highlight.
- ✅ Active Projects section reads `Active Projects · 0` with the empty-state
  CTA pointing to `/projects`.
- ✅ Activity Feed renders the empty state ("No recent activity — start a
  timer to see your work here.").
- ✅ No console errors. No "NaN" / "Infinity" / "—" anywhere.

---

## 5. Create the demo dataset

In the **Projects & Clients** section:

1. Create a client `Acme Corp` (industry: `Design`, email:
   `hello@acme.test`).
2. Add an active project under that client: `Brand Refresh` — Budget
   `$8000`, hourly rate `$120`, deadline 30 days from today, team member
   `Alice Chen`.
3. Add a task `UI Design` (type `deliverable`, billable, estimated 20h).

Return to `/dashboard`. The Active Projects grid now shows one card:
`Brand Refresh / Acme Corp`, burn bar at 0%, deadline chip "30d", one
avatar.

---

## 6. Start a timer from the dashboard

1. Click **Start timer** in the Timer Card (or in the quick-action row).
2. The app routes to `/time-tracker` (FR-071).
3. In Time Tracker, start a timer on `Brand Refresh / UI Design` with
   description "Quickstart demo session".
4. Return to `/dashboard` (browser back button is fine).

Within 60 seconds (and within 2 seconds of the start mutation completing —
the dashboard's TanStack invalidation hits `qk.dashboard()` per R-019):

- ✅ Timer Card shows the live elapsed time incrementing every second.
- ✅ The "Live" indicator pulses red.
- ✅ Today's Hours and Billable Hours tiles tick forward (R-004
  in-progress contribution).
- ✅ Today's column in the Weekly Chart grows.
- ✅ Activity Feed shows the new `timer-start` event at the top with the
  emerald play icon.

---

## 7. Stop the timer from the dashboard

1. Click **Stop** in the Timer Card.
2. The Timer Card flips to its idle state within 1 second (FR-012 + FR-091
  invalidation).
3. The new `time-entry` event appears at the top of the Activity Feed
  within 2 seconds.
4. The `Brand Refresh` project card's burn bar moves to reflect the new
   `loggedHours`.

---

## 8. Goal indicator

In SQL Management Studio (or `dotnet ef database update` console):

```sql
UPDATE UserPreferences SET DailyHoursGoal = 4 WHERE UserId = '<your-user-guid>';
```

Reload `/dashboard`. If you've logged 2 hours today, the Daily Goal
indicator now shows `50%` (was `25%` when goal was 8). Restore to 8 when
you're done:

```sql
UPDATE UserPreferences SET DailyHoursGoal = 8 WHERE UserId = '<your-user-guid>';
```

Try `25`: the SQL `CHECK` constraint rejects the update.

---

## 9. `project-status` synthetic event

Force a project to ≥ 90% burn:

```sql
-- Bring Brand Refresh to ~95% burn by adding a synthetic high-value entry.
-- (In production you'd just log enough hours; this is the quickest path.)
INSERT INTO TimeEntries (Id, UserId, StartedAt, EndedAt, Description,
                         ProjectId, ProjectTaskId, IsBillable, HourlyRate,
                         Earnings, CreatedAt, UpdatedAt, IsDeleted)
VALUES (NEWID(), '<your-user-guid>',
        DATEADD(hour, -8, GETUTCDATE()), GETUTCDATE(),
        'Quickstart burn',
        '<brand-refresh-project-id>', NULL, 1, 950.00, 7600.00,
        GETUTCDATE(), GETUTCDATE(), 0);
```

Reload `/dashboard`. The activity feed now includes one
**Budget threshold reached** event with severity `warning`, the amber
triangle icon, and `timestamp = now`. Delete the row (`UPDATE
TimeEntries SET IsDeleted = 1 WHERE Description = 'Quickstart burn'`) and
the event disappears on the next poll.

---

## 10. Deferred Spec 005 actions

1. Click **Create invoice** in the quick-action row. A toast / inline
   banner appears reading "Invoicing ships in Spec 005". No navigation.
2. Click **View all** in the activity feed. A toast reads "Full activity
   log ships in Spec 005". No navigation.

---

## 11. Polling behavior

1. Open the dashboard, leave it focused. Open DevTools → Network. You should
   see `GET /api/v1/dashboard` re-fire roughly every 60 seconds.
2. Switch to another browser tab. Polling pauses (no requests).
3. Return to the dashboard tab. An immediate refetch fires on focus return
   (FR-091a).
4. The Timer Card's elapsed seconds keep ticking client-side at 1 Hz
   regardless of poll state (R-008).

---

## 12. Full-page error + retry (FR-094 / Q8)

1. Stop the API (`Ctrl+C` in the dotnet run terminal).
2. Reload `/dashboard`. Within a few seconds the full-page error UI
   appears: an alert-triangle icon, a "Couldn't load the dashboard"
   heading, a description, and a focused **Retry** button.
3. Restart the API.
4. Click **Retry**. The dashboard loads (per-region skeletons appear,
   then the populated layout).

---

## 13. Accessibility check

Run the a11y CI gate locally:

```pwsh
cd frontend
npm run test -- a11y/dashboardScreens.axe.test.tsx
```

Expected output: zero serious / critical violations at both 1280px and
360px viewports (SC-005).

---

## Troubleshooting

| Symptom | Likely cause | Fix |
|---|---|---|
| `400 Bad Request` on `/api/v1/dashboard` with invalid `tz` | Should NOT happen — invalid tz silently falls back (R-016). | Check `DashboardController` and `LocalCalendar` for an early throw. |
| `goalPercent` reads `0` for a non-zero `totalSeconds` | `DailyHoursGoal` column missing or rolled back. | Re-run `dotnet ef database update`. |
| Activity feed shows synthetic events with stale timestamps | Spec was implemented with the entry-crossing timestamp instead of `now` (Q7). | Update `ActivityFeedQuery.BuildProjectStatusEventsAsync` to set `Timestamp = clock.UtcNow`. |
| Activity feed missing historical timer events | `TimerEvent` not being appended in `TimerService.StartAsync` / `StopAsync`. | Check the same-transaction append step. |
| Burn bar wrong for hours-budget project | Burn math used `loggedAmount` instead of `loggedHours`. | See data-model.md §5.5 — the `ProjectHealthExpression.BurnPercent` switches on `BudgetType`. |
| Project Card shows wrong client name after rename | LINQ projection cached client name on the row. | Confirm the projection joins `Clients` on every read (not via a cached navigation property). |
| Dashboard tab burns CPU when in background | `refetchIntervalInBackground` not set to `false`. | Fix `useDashboard` config. |
| Stop button on Timer Card doesn't update tiles | Mutation not invalidating `qk.dashboard()`. | Check `useTimerMutations.stopMutation.onSuccess`. |

---

## Done when

- [ ] All twelve steps above produce the expected results without console
      errors.
- [ ] `dotnet test` and `npm run test` both pass green.
- [ ] The dashboard route renders correctly at both 1280px and 360px
      viewports (resize the browser).
- [ ] The post-login redirect lands on `/dashboard` (clear cookies and
      sign in fresh).
- [ ] `CHANGELOG.md` carries the Spec 004 entry.
