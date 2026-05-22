# Changelog

- Spec 004 — Dashboard: live active-timer panel with 1-Hz client tick, day/week summary tiles with running-timer contribution, active-projects list with health indicators, activity feed merging TimerEvents + TimeEntries + synthetic project-status events, `GET /api/v1/dashboard?tz=` endpoint, TanStack Query invalidation on all 10 mutations, WCAG 2.1 AA at 1280 px and 360 px.
- Spec 003 — Projects and Clients: added Client CRUD, extended Project/Task with budget+status+health, wired Time Tracker picker to real data, added Time Logged tab and last-selected-client preference.
- Spec 002 — Time Tracker: timer start/stop, manual time-entry CRUD, projects + tasks CRUD, daily insights, gap detection, weekly timesheet with cell-replace confirmation, WCAG 2.1 AA, responsive 360 px, auth-scope contract (401/404 cross-user isolation).
- Spec 001 — Shell: authenticated shell, register/sign-in/sign-out, six section stubs, returnTo allow-list, WCAG 2.1 AA gate on CI.
- Spec 000 — Foundation: solution scaffold, EF Core + Identity + JWT, layer tests, frontend scaffold.
