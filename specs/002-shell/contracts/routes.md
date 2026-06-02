# Contract: Route Table, Active Nav, and `returnTo` Allow-List

**Spec**: [../spec.md](../spec.md) — Q2 clarification, FR-006 / FR-008 / FR-017 / FR-018 / FR-020, R-005, R-010

## Public routes (no session required)

| Path        | Renders                  | Notes                                                                                                  |
| ----------- | ------------------------ | ------------------------------------------------------------------------------------------------------ |
| `/login`    | `SignInPage`             | Reads `?returnTo=<path>` and (if validated) forwards to that path after a successful sign-in.          |
| `/register` | `RegisterPage`           | On success, treats the response identically to sign-in: writes the session and forwards to `/dashboard` (or to a validated `returnTo` if present). |

If an **authenticated** user navigates to `/login` or `/register`, the router immediately redirects to the default landing route (`/dashboard`) or to a validated `returnTo` if one was on the URL.

## Protected routes (session required)

| Path             | Renders                | Source of truth        |
| ---------------- | ---------------------- | ---------------------- |
| `/dashboard`     | `DashboardStub`        | `NAV_ITEMS_BASE[0]`    |
| `/time-tracker`  | `TimeTrackerStub`      | `NAV_ITEMS_BASE[1]`    |
| `/projects`      | `ProjectsStub`         | `NAV_ITEMS_BASE[2]`    |
| `/reports`       | `ReportsStub`          | `NAV_ITEMS_BASE[3]`    |
| `/team`          | `TeamStub`             | `NAV_ITEMS_BASE[4]`    |
| `/notifications` | `NotificationsStub`    | `NAV_ITEMS_BASE[5]`    |
| `*` (catch-all)  | `NotFoundStub`         | In-shell 404           |

Every protected route is wrapped by `<ProtectedRoute>`, which:

1. Reads `useAuth().session`.
2. If `session` is `null` AND `isLoading` is `false`: navigates to `/login?returnTo=<currentPathnameAndSearch>` via `<Navigate />`. The pathname is passed verbatim into `returnTo`; the validator on the receiving end re-enforces the allow-list.
3. If `session` exists: renders `<Outlet />` inside `<ShellLayout>`.

## Default and root behavior

| Trigger                                                         | Behavior                                                              |
| --------------------------------------------------------------- | --------------------------------------------------------------------- |
| Unauthenticated visitor lands on `/`                            | Redirect to `/login`.                                                 |
| Authenticated user lands on `/`                                 | Redirect to `/dashboard`.                                             |
| Unauthenticated visitor lands on `/<unknown-path>`              | Redirect to `/login` (no `returnTo` — unknown paths aren't allow-listed). |
| Authenticated user lands on `/<unknown-path>`                   | Render `NotFoundStub` inside the shell. The active nav is "none."     |

## `returnTo` allow-list (FR-018, R-005)

`validateReturnTo(raw: string | null): "/dashboard" | SafeReturnTo` returns either the default landing route or the validated input. The function is the **only** place in the codebase that consumes a raw `returnTo` value.

### Validation rules

```text
1. raw == null                                  →  return "/dashboard"
2. raw == ""                                    →  return "/dashboard"
3. raw[0] != "/"                                →  return "/dashboard"
4. raw[0:2] == "//"                             →  return "/dashboard"   (protocol-relative URL)
5. raw contains ":"                             →  return "/dashboard"   (blocks javascript:, data:)
6. first segment(raw) not in ALLOW              →  return "/dashboard"
7. otherwise                                    →  return raw
```

`ALLOW = { "dashboard", "time-tracker", "projects", "reports", "team", "notifications" }` (sourced from `NAV_ITEMS_BASE`).

### Examples

| Input `raw`                                | Result                          |
| ------------------------------------------ | ------------------------------- |
| `null`                                     | `/dashboard`                    |
| `""`                                       | `/dashboard`                    |
| `"/dashboard"`                             | `/dashboard`                    |
| `"/projects"`                              | `/projects`                     |
| `"/projects/123"`                          | `/projects/123`                 |
| `"//evil.example/dashboard"`               | `/dashboard` (rule 4)           |
| `"https://evil.example/dashboard"`         | `/dashboard` (rule 5)           |
| `"javascript:alert(1)"`                    | `/dashboard` (rule 5)           |
| `"/admin"`                                 | `/dashboard` (rule 6)           |
| `"dashboard"` (no leading `/`)             | `/dashboard` (rule 3)           |

## Active-nav derivation (R-010, FR-003)

```text
deriveActiveItem(pathname, NAV_ITEMS_BASE):
  for item in NAV_ITEMS_BASE:
    if pathname == item.href:                        →  match exact
    if pathname.startsWith(item.href + "/"):         →  match prefix (for deep links like /projects/:id)
  return undefined
```

`ShellLayout` constructs the `NavigationItem[]` it hands to `<AppShell>` by mapping each base item to `{ ...item, isActive: item === active }`. On unknown routes (where `deriveActiveItem` returns `undefined`), every item is rendered with `isActive: false` — `NotFoundStub` still appears inside the shell but no nav item is highlighted.

## API client behavior on auth boundaries

| Endpoint response                            | API client `ApiResult` variant | Page behavior                                                                       |
| -------------------------------------------- | ------------------------------ | ----------------------------------------------------------------------------------- |
| `POST /auth/login` → 200                     | `{ kind: 'ok', value: Session }` | Write session, navigate to validated `returnTo` or `/dashboard`.                  |
| `POST /auth/login` → 401                     | `{ kind: 'credential' }`       | Render the generic credential-failure message (FR-014). No detail leak.             |
| `POST /auth/register` → 201                  | `{ kind: 'ok', value: Session }` | Same as sign-in.                                                                  |
| `POST /auth/register` → 400 (policy failure) | `{ kind: 'validation', errors }` | Show field errors next to the password input.                                     |
| `POST /auth/register` → 409 (duplicate email) | `{ kind: 'validation', errors }` | Show the "this email is already registered, sign in instead" message (FR-015).   |
| Any protected request → 401                  | `{ kind: 'credential' }` *(treated as session-invalidation)* | API client calls `sessionStorage.clear()`; provider sets session to `null`; route guard redirects to `/login?returnTo=…` (FR-020). |
| Any request → fetch reject / timeout / 5xx   | `{ kind: 'transport', reason }` | Render the generic transport-error message; re-enable submit. No auto-retry (FR-015a, Q3). |
