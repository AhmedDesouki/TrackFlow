---

description: "Tasks for Spec 001 — Shell"
---

# Tasks: Spec 001 — Shell

**Input**: Design documents from `specs/002-shell/`
**Prerequisites**: [plan.md](./plan.md), [spec.md](./spec.md), [research.md](./research.md), [data-model.md](./data-model.md), [contracts/](./contracts/), [quickstart.md](./quickstart.md)

**Tests**: Spec 001 explicitly requires tests (FR-026a, SC-010, plus the spec's own assertions about route guard, returnTo validation, and session storage). Test tasks are included.

**Organization**: Tasks are grouped by user story to enable independent implementation and testing. **One task = one commit**, format `[T###] <description>`.

> **For the implementer (any LLM):** Every task names an exact file path. Where a task's outcome is non-obvious, an `Acceptance:` block names the concrete success criterion. Where the file's content shape matters, a `Skeleton:` block names the required exports, props, or signatures. Always cite the FR / A / R / Q tag the work satisfies; if a clarification is missing from the named source files, **stop and ask** rather than improvise — Spec 001 explicitly forbids inventing new UI components and silently extending Foundation contracts.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies on incomplete tasks)
- **[Story]**: Maps the task to a user story (US1..US5). Setup, Foundational, and Polish tasks have no story label.
- Every task lists exact file paths.

## Path Conventions

This spec is **frontend-only**. All file paths are relative to the repo root (`D:\Side_PRJs\TrackFlow`).

- **Frontend source**: `frontend/src/`
- **Frontend tests**: `frontend/src/__tests__/`
- **Frontend config**: `frontend/` (root of the Vite project)
- **Locked exports — DO NOT MODIFY**: `product-plan/shell/components/` (Constitution VII)
- **Backend**: untouched in this spec (A-009)

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Install the dependencies, set up the test runner, and create the empty directory tree.

- [ ] T001 Add runtime + dev dependencies in `frontend/package.json` by running this single command from the `frontend/` directory: `npm install react-router-dom@^6.28.0 && npm install -D vitest@^2 @testing-library/react@^16 @testing-library/user-event@^14 @testing-library/jest-dom@^6 jsdom@^25 vitest-axe@^0.1`. Acceptance: `frontend/package.json` lists `react-router-dom` under `dependencies` and the five test packages under `devDependencies`; `frontend/package-lock.json` is updated; no other dependency changes.
- [ ] T002 Add the `test` script to `frontend/package.json`. In the `scripts` block, append `"test": "vitest run"` and `"test:watch": "vitest"`. Acceptance: `npm test` from `frontend/` invokes Vitest (it will report "no tests" until later tasks add them).
- [ ] T003 Configure Vitest by editing `frontend/vite.config.ts`. Add a `test` section: `test: { environment: 'jsdom', globals: true, setupFiles: ['./vitest.setup.ts'] }`. Also add `/// <reference types="vitest" />` as the first line. Acceptance: `npm test` runs without complaining about missing config; jsdom is used.
- [ ] T004 [P] Create `frontend/vitest.setup.ts` with the exact content below. This registers `@testing-library/jest-dom` matchers and the `vitest-axe` accessibility matcher globally. Skeleton:

  ```ts
  import '@testing-library/jest-dom/vitest'
  import { expect } from 'vitest'
  import * as axeMatchers from 'vitest-axe/matchers'
  expect.extend(axeMatchers)
  ```

  Acceptance: The file exists; `npm test` does not error on missing modules.

- [ ] T005 [P] Create the empty directory tree under `frontend/src/`: `api/`, `auth/`, `routes/`, `shell/`, `pages/auth/`, `pages/sections/`. Add a `.gitkeep` file to each so the empty folders are committed. Acceptance: `git status` shows six new `.gitkeep` files under those directories.
- [ ] T006 [P] Create the test directory tree under `frontend/src/__tests__/`: `auth/`, `routes/`, `a11y/`. Add a `.gitkeep` file to each. Acceptance: `git status` shows three new `.gitkeep` files under those directories.

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Type definitions, infrastructure modules, and the empty router scaffold that every user story depends on. **No user-story work may begin until this phase is complete.**

- [ ] T007 Create `frontend/src/auth/sessionStorage.ts` with three exported functions and the `Session` type. Skeleton:

  ```ts
  export interface Session {
    accessToken: string
    tokenType: 'Bearer'
    userId: string
    email: string
    expiresAt: Date
  }
  const KEY = 'trackflow.session.v1'
  export function readSession(): Session | null { /* ... */ }
  export function writeSession(s: Session): void { /* ... */ }
  export function clearSession(): void { /* ... */ }
  ```

  Behaviors per `contracts/session-storage.md`: `readSession()` returns `null` if the key is absent, malformed JSON, missing fields, has `tokenType !== 'Bearer'`, or `expiresAt <= now`; in the invalid cases it calls `clearSession()` first. `writeSession()` JSON-encodes the session with `expiresAt.toISOString()`. `clearSession()` calls `localStorage.removeItem(KEY)`. Acceptance: file exports the four symbols; no other side effects.

- [ ] T008 Create `frontend/src/auth/returnTo.ts` with the `validateReturnTo` function. Skeleton:

  ```ts
  const ALLOW = ['dashboard', 'time-tracker', 'projects', 'reports', 'team', 'notifications'] as const
  export function validateReturnTo(raw: string | null): string {
    /* return '/dashboard' if any of rules 1..6 in contracts/routes.md fail; otherwise return raw */
  }
  ```

  Apply exactly the seven rules listed in `contracts/routes.md` under "`returnTo` allow-list" (null, empty, no leading `/`, `//`, contains `:`, first segment not in `ALLOW`, otherwise return `raw`). Acceptance: file exports `validateReturnTo` only.

- [ ] T009 Create `frontend/src/routes/routeTable.ts` exporting the shared navigation source of truth. Skeleton:

  ```ts
  export interface NavItemBase { label: string; href: string }
  export const NAV_ITEMS_BASE: ReadonlyArray<NavItemBase> = [
    { label: 'Dashboard',           href: '/dashboard'     },
    { label: 'Time Tracker',        href: '/time-tracker'  },
    { label: 'Projects & Clients',  href: '/projects'      },
    { label: 'Reports & Invoices',  href: '/reports'       },
    { label: 'Team Management',     href: '/team'          },
    { label: 'Notifications',       href: '/notifications' },
  ]
  export function deriveActiveItem(pathname: string): NavItemBase | undefined {
    /* exact match OR pathname.startsWith(item.href + '/') — R-010 */
  }
  ```

  Acceptance: Both `NAV_ITEMS_BASE` and `deriveActiveItem` are exported; the array is in the exact label/order shown.

- [ ] T010 Create `frontend/src/api/client.ts` exporting `ApiResult<T>` and a thin `request` function. Skeleton:

  ```ts
  export type ApiResult<T> =
    | { kind: 'ok';         value: T }
    | { kind: 'credential'; status: 401 }
    | { kind: 'validation'; status: 400 | 409; errors: Record<string, string[]>; problem: unknown }
    | { kind: 'transport';  reason: 'offline' | 'timeout' | 'server-error' }

  const BASE_URL = import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5141'
  export async function postJson<T>(path: string, body: unknown, accessToken?: string): Promise<ApiResult<T>> { /* ... */ }
  export async function getJson<T>(path: string, accessToken?: string): Promise<ApiResult<T>> { /* ... */ }
  ```

  Behaviors: Build `${BASE_URL}${path}`. Set `Content-Type: application/json` on POSTs. If `accessToken` is provided, set `Authorization: Bearer ${accessToken}`. Wrap `fetch` in a `try/catch` — any thrown error returns `{ kind: 'transport', reason: 'offline' }`. On `response.ok`, parse JSON and return `{ kind: 'ok', value }`. On 401 return `{ kind: 'credential', status: 401 }`. On 400 or 409 parse the body as `ProblemDetails` and return `{ kind: 'validation', status, errors: problem.errors ?? {}, problem }`. On 5xx return `{ kind: 'transport', reason: 'server-error' }`. On other 4xx fall through to `{ kind: 'transport', reason: 'server-error' }`. Acceptance: matches `contracts/routes.md` "API client behavior on auth boundaries" table.

- [ ] T011 Create `frontend/src/auth/AuthContext.tsx` with the provider and the `useAuth` hook. Skeleton:

  ```tsx
  import { createContext, useContext, useEffect, useState, type ReactNode } from 'react'
  import { readSession, writeSession, clearSession, type Session } from './sessionStorage'
  import { postJson, type ApiResult } from '../api/client'

  export interface AuthContextValue {
    session: Session | null
    isLoading: boolean
    signIn: (email: string, password: string) => Promise<ApiResult<Session>>
    register: (email: string, password: string) => Promise<ApiResult<Session>>
    signOut: () => void
  }
  const Ctx = createContext<AuthContextValue | null>(null)
  export function AuthProvider({ children }: { children: ReactNode }) { /* ... */ }
  export function useAuth(): AuthContextValue { /* throws if used outside provider */ }
  ```

  Behaviors:
  - `useState<Session | null>(null)` + `isLoading: true` initially.
  - On mount, call `readSession()`; if non-null, set `session` to it. Set `isLoading: false`.
  - `signIn(email, password)` calls `postJson<AuthResponseDTO>('/api/v1/auth/login', { email, password })`. On `ok`, build a `Session` (`expiresAt: new Date(value.expiresAt)`), call `writeSession(s)`, set state, and return `{ kind: 'ok', value: s }`. On any other result, return it as-is.
  - `register(email, password)` does the same with `/api/v1/auth/register` (note: API returns 201 for register; `postJson` already handles `response.ok` for both 200 and 201).
  - `signOut()` calls `clearSession()` and sets `session` to `null`.
  - On any 401 returned from `signIn`/`register`, do NOT clear (a credential failure isn't a session invalidation here). The 401-on-protected-call clearing belongs in T040 (US5).
  - The `AuthResponseDTO` type matches `specs/001-foundation/contracts/auth.yaml` `AuthResponse`: `{ accessToken: string; tokenType: 'Bearer'; expiresAt: string; userId: string; email: string }`.

  Acceptance: `useAuth()` throws a clear error when called without a provider in the tree.

- [ ] T012 Create `frontend/src/shell/ShellLayout.tsx` that wraps `<AppShell>` from `product-plan/`. Skeleton:

  ```tsx
  import { useLocation, useNavigate, Outlet } from 'react-router-dom'
  import { AppShell, type NavigationItem } from '../../../product-plan/shell/components'
  import { NAV_ITEMS_BASE, deriveActiveItem } from '../routes/routeTable'
  import { useAuth } from '../auth/AuthContext'

  export function ShellLayout() {
    const { pathname } = useLocation()
    const navigate = useNavigate()
    const { session, signOut } = useAuth()
    const active = deriveActiveItem(pathname)
    const items: NavigationItem[] = NAV_ITEMS_BASE.map(i => ({ ...i, isActive: i === active }))
    const name = session ? session.email.split('@')[0] : 'User'
    return (
      <AppShell
        navigationItems={items}
        user={{ name, email: session?.email }}
        onNavigate={(href) => navigate(href)}
        onLogout={() => { signOut(); navigate('/login') }}
      >
        <Outlet />
      </AppShell>
    )
  }
  ```

  Notes: Do NOT modify `product-plan/shell/components/AppShell.tsx` (Constitution VII). Import path goes up three levels from `frontend/src/shell/`. Acceptance: `ShellLayout` renders without prop errors when wrapped in `<AuthProvider>` and `<MemoryRouter>`.

- [ ] T013 Create `frontend/src/routes/ProtectedRoute.tsx`. Skeleton:

  ```tsx
  import { Navigate, useLocation } from 'react-router-dom'
  import { useAuth } from '../auth/AuthContext'
  import { type ReactNode } from 'react'

  export function ProtectedRoute({ children }: { children: ReactNode }) {
    const { session, isLoading } = useAuth()
    const location = useLocation()
    if (isLoading) return null
    if (!session) {
      const returnTo = location.pathname + location.search
      return <Navigate to={`/login?returnTo=${encodeURIComponent(returnTo)}`} replace />
    }
    return <>{children}</>
  }
  ```

  Acceptance: When `session === null` and `isLoading === false`, the component renders `<Navigate>` to `/login?returnTo=…` with the current path encoded. When `session` is non-null, it renders its children.

- [ ] T014 Create `frontend/src/routes/AppRouter.tsx` with the empty router scaffold — user-story phases will register routes inside it. Skeleton:

  ```tsx
  import { createBrowserRouter, RouterProvider, Navigate } from 'react-router-dom'
  import { AuthProvider } from '../auth/AuthContext'
  import { ProtectedRoute } from './ProtectedRoute'
  import { ShellLayout } from '../shell/ShellLayout'

  // Lazy-import the page components in subsequent tasks; for now the router has only the redirect.
  const router = createBrowserRouter([
    { path: '/', element: <Navigate to="/dashboard" replace /> },
    // user-story phases will add /login, /register, the six section routes, and the catch-all here
  ])

  export function AppRouter() {
    return (
      <AuthProvider>
        <RouterProvider router={router} />
      </AuthProvider>
    )
  }
  ```

  Acceptance: `import { AppRouter } from './routes/AppRouter'` succeeds; the router has at minimum the `/` redirect; subsequent tasks edit this file to add more routes.

- [ ] T015 Edit `frontend/src/main.tsx` so the app mounts `<AppRouter />` instead of the placeholder `<App />`. Replace the existing `<StrictMode><App /></StrictMode>` with `<StrictMode><AppRouter /></StrictMode>`. Remove the `import App from './App.tsx'` line and replace with `import { AppRouter } from './routes/AppRouter'`. Keep the `import './index.css'` line and the `import type {} from '../../product-plan/data-shapes/overview'` reference (it validates the path resolves). Acceptance: `npm run dev` boots without runtime errors; the page redirects from `/` to `/dashboard` (which currently 404s because routes haven't been registered yet — that's expected here).

- [ ] T016 Delete `frontend/src/App.tsx`. It is no longer mounted and remains as confusing dead code. Acceptance: file is removed; `npm run dev` still builds.

**Checkpoint**: Foundation ready — every user story below can now register routes, call the API client, and rely on `useAuth()`.

---

## Phase 3: User Story 1 — Returning user signs in and lands inside the authenticated shell (Priority: P1) 🎯 MVP

**Goal**: A previously registered user signs in on `/login`, gets persisted into `localStorage`, and lands on `/dashboard` inside the shell with their identity in the user menu and Dashboard highlighted as the active navigation item.

**Independent Test**: From the quickstart "End-to-end demo" step 1 (use a pre-seeded account) skipping the registration form: paste the email/password on `/login`, click Sign In, observe the shell on `/dashboard`. Active nav item is Dashboard; user menu shows the email-derived name.

### Tests for US1

- [ ] T017 [P] [US1] Create `frontend/src/__tests__/auth/sessionStorage.test.ts`. Cover: (a) `writeSession` + `readSession` round-trips a valid session; (b) `readSession` returns `null` when the key is absent; (c) `readSession` returns `null` and calls `removeItem` when JSON is malformed; (d) `readSession` returns `null` when `tokenType !== 'Bearer'`; (e) `readSession` returns `null` when `expiresAt` is in the past. Use `vi.useFakeTimers()` to control `Date.now()` for case (e). Acceptance: all 5 cases pass.
- [ ] T018 [P] [US1] Create `frontend/src/__tests__/auth/returnTo.test.ts`. Cover every example row in `contracts/routes.md` "Examples" table for `validateReturnTo`: `null`, `""`, `/dashboard`, `/projects`, `/projects/123`, `//evil.example/dashboard`, `https://evil.example/dashboard`, `javascript:alert(1)`, `/admin`, `dashboard`. Each assertion checks the exact return value (`'/dashboard'` for the failure cases; the input string for the success cases). Acceptance: 10 cases pass.
- [ ] T019 [P] [US1] Create `frontend/src/__tests__/routes/ProtectedRoute.test.tsx`. Render `<MemoryRouter initialEntries={['/dashboard']}><AuthProvider><Routes>...</Routes></AuthProvider></MemoryRouter>` with two cases: (a) no session in localStorage → expect the rendered output to contain the navigation marker `to=/login?returnTo=%2Fdashboard` (use `useLocation` in a probe component to assert), (b) session present in localStorage → expect the child `<div data-testid="protected">ok</div>` to render. Acceptance: both cases pass.

### Implementation for US1

- [ ] T020 [US1] Create `frontend/src/pages/auth/SignInPage.tsx` — the public `/login` page. Skeleton:

  ```tsx
  import { useState } from 'react'
  import { useNavigate, useSearchParams, Link } from 'react-router-dom'
  import { useAuth } from '../../auth/AuthContext'
  import { validateReturnTo } from '../../auth/returnTo'

  export function SignInPage() {
    const { signIn } = useAuth()
    const [params] = useSearchParams()
    const navigate = useNavigate()
    const [email, setEmail] = useState('')
    const [password, setPassword] = useState('')
    const [submitting, setSubmitting] = useState(false)
    const [error, setError] = useState<null | 'credential' | 'transport'>(null)

    async function onSubmit(e: React.FormEvent) {
      e.preventDefault()
      setSubmitting(true); setError(null)
      const result = await signIn(email, password)
      setSubmitting(false)
      if (result.kind === 'ok') {
        const target = validateReturnTo(params.get('returnTo'))
        navigate(target, { replace: true })
        return
      }
      if (result.kind === 'credential') setError('credential')
      else setError('transport')
    }
    // markup uses locked tokens: violet primary, slate neutrals, Space Grotesk heading, Inter body
  }
  ```

  Required markup behavior:
  - `<h1>` uses Space Grotesk and reads "Sign in to TrackFlow".
  - Two `<label>`+`<input>` pairs (Email, Password). `type="email"` and `type="password"`. Both have `required` and a `htmlFor` linking to the input id.
  - Submit button uses `bg-violet-600 hover:bg-violet-700` Tailwind classes; disabled when `submitting` (FR-027).
  - On `error === 'credential'`: render `<div role="alert">` with text exactly "Incorrect email or password." (FR-014; never leak which one is wrong).
  - On `error === 'transport'`: render `<div role="alert">` with text exactly "We couldn't reach TrackFlow. Please try again." (FR-015a, Q3).
  - A "Create account" link to `/register` (`<Link to="/register">`).
  - Page is centered with `min-h-screen flex items-center justify-center bg-slate-50 dark:bg-slate-950`.

  Acceptance: file exists; the page renders without runtime errors; all the locked tokens are present.

- [ ] T021 [US1] Create `frontend/src/pages/sections/DashboardStub.tsx`. Skeleton:

  ```tsx
  import { LayoutDashboard } from 'lucide-react'
  export function DashboardStub() {
    return (
      <section className="p-8" aria-labelledby="dashboard-title">
        <div className="flex items-center gap-3 mb-4">
          <LayoutDashboard className="w-7 h-7 text-violet-600" strokeWidth={2} />
          <h1 id="dashboard-title" style={{ fontFamily: "'Space Grotesk', sans-serif" }} className="text-3xl font-bold text-slate-900 dark:text-slate-100">Dashboard</h1>
        </div>
        <p style={{ fontFamily: 'Inter, sans-serif' }} className="text-slate-600 dark:text-slate-400 max-w-prose">
          The dashboard ships in Spec 004 — Dashboard. This placeholder confirms the route resolves inside the authenticated shell.
        </p>
      </section>
    )
  }
  ```

  Acceptance: file exists; uses only locked tokens (violet/slate) and locked fonts; no new icons beyond `lucide-react` (R-012).

- [ ] T022 [US1] Edit `frontend/src/routes/AppRouter.tsx` to register the public `/login` route and a protected `/dashboard` route. Update the `createBrowserRouter` call's array so it contains, in order:

  ```ts
  { path: '/',          element: <RootRedirect /> },                                  // small helper component below
  { path: '/login',     element: <SignInPage /> },
  {
    path: '/',
    element: <ProtectedRoute><ShellLayout /></ProtectedRoute>,
    children: [
      { path: 'dashboard', element: <DashboardStub /> },
    ],
  },
  ```

  Also add a `RootRedirect` component inside the same file: it reads `useAuth().session` and `useAuth().isLoading`; if loading returns `null`; if session exists returns `<Navigate to="/dashboard" replace />`; else returns `<Navigate to="/login" replace />`. Imports needed at the top of the file: `SignInPage`, `DashboardStub`, `useAuth`. Acceptance: navigating to `/` while signed out lands on `/login`; signing in routes to `/dashboard` showing the shell + user menu.

- [ ] T023 [US1] Create `frontend/src/__tests__/auth/SignInPage.test.tsx`. Cover: (a) renders the email and password labels and the submit button; (b) submitting valid credentials calls the API client (mock `signIn` on a wrapping `<AuthProvider>` substitute, OR mock `globalThis.fetch` to return 200 with a fake AuthResponse), and on success the URL navigates to the validated `returnTo` or `/dashboard`; (c) on a 401 credential result, the alert contains the exact text "Incorrect email or password."; (d) on a thrown fetch (offline simulation), the alert contains "We couldn't reach TrackFlow. Please try again." and the submit button is re-enabled (no auto-retry observable in the next 100ms); (e) the submit button is disabled while a submission is pending. Use `@testing-library/react` + `userEvent`. Acceptance: 5 cases pass; no test relies on real network.
- [ ] T024 [US1] Create `frontend/src/__tests__/a11y/signin.axe.test.tsx`. Render `<MemoryRouter><SignInPage /></MemoryRouter>` and run `await axe(container, { runOnly: { type: 'tag', values: ['wcag2a','wcag2aa','wcag21a','wcag21aa'] } })`; assert `expect(results).toHaveNoViolations()`. Acceptance: passes with zero violations (SC-010).
- [ ] T025 [US1] Manual demo step: run `dotnet run --project src/TrackFlow.API` in one terminal and `cd frontend && npm run dev` in another. With a pre-registered account (or one created via Swagger / curl to `/api/v1/auth/register`), navigate to `http://localhost:5173/`, observe the redirect to `/login`, sign in, observe the redirect to `/dashboard` with the shell, the email-derived name in the user menu, and Dashboard active. Acceptance: every step in this demo flow succeeds; quickstart.md section "1." (pre-existing-account variant) passes.

**Checkpoint**: US1 is independently demoable. The MVP slice is complete.

---

## Phase 4: User Story 2 — New user registers and reaches the authenticated shell (Priority: P2)

**Goal**: A first-time visitor follows "Create account" from `/login`, supplies email + password on `/register`, and lands on `/dashboard` without an extra sign-in step.

**Independent Test**: From `/login`, click "Create account", submit a fresh email and a policy-compliant password, land on `/dashboard`. Submit a password that violates the policy: form shows field-level errors and does not submit. Submit a duplicate email: see the inline "already registered" message with a link back to sign-in.

### Tests for US2

- [ ] T026 [P] [US2] Create `frontend/src/__tests__/auth/passwordPolicy.test.ts`. Cover: (a) `"swift-river-7"` → `{ ok: true, reasons: [] }`; (b) `"short9a"` → `ok: false` with reason mentioning length; (c) `"no-digits-here"` → `ok: false` with reason mentioning digit; (d) `"NODIGITSORLOWER1"` → `ok: false` with reason mentioning lowercase; (e) `"x".repeat(9) + "1"` → `ok: false`, reason length-related (boundary at exactly 9). Acceptance: all 5 cases pass.

### Implementation for US2

- [ ] T027 [P] [US2] Create `frontend/src/auth/passwordPolicy.ts`. Skeleton:

  ```ts
  export interface PasswordCheck { ok: boolean; reasons: string[] }
  export function validatePassword(value: string): PasswordCheck {
    const reasons: string[] = []
    if (value.length < 10) reasons.push('Password must be at least 10 characters long.')
    if (!/[0-9]/.test(value)) reasons.push('Password must contain at least one digit.')
    if (!/[a-z]/.test(value)) reasons.push('Password must contain at least one lowercase letter.')
    return { ok: reasons.length === 0, reasons }
  }
  ```

  Mirrors Foundation server policy (R-005 in Foundation; R-009 in this spec; FR-013). Acceptance: file exports `PasswordCheck` and `validatePassword`.

- [ ] T028 [US2] Create `frontend/src/pages/auth/RegisterPage.tsx` — the public `/register` page. Same layout/styling rules as `SignInPage` (locked tokens, locked fonts, centered card). Skeleton:

  ```tsx
  import { useState } from 'react'
  import { useNavigate, useSearchParams, Link } from 'react-router-dom'
  import { useAuth } from '../../auth/AuthContext'
  import { validateReturnTo } from '../../auth/returnTo'
  import { validatePassword } from '../../auth/passwordPolicy'

  export function RegisterPage() {
    const { register } = useAuth()
    const [params] = useSearchParams()
    const navigate = useNavigate()
    const [email, setEmail] = useState('')
    const [password, setPassword] = useState('')
    const [submitting, setSubmitting] = useState(false)
    const [error, setError] = useState<null | 'duplicate' | 'transport' | 'validation'>(null)
    const passwordCheck = validatePassword(password)

    async function onSubmit(e: React.FormEvent) { /* ... */ }
    // ...
  }
  ```

  Required behaviors:
  - On every render compute `passwordCheck = validatePassword(password)`. Render `passwordCheck.reasons` as a `<ul>` of field-level error messages beneath the password input (FR-013). The list is hidden when `password === ''`.
  - Submit button disabled when `submitting`, when `email === ''`, or when `!passwordCheck.ok`.
  - On submit: call `register(email, password)`. On `ok`, `navigate(validateReturnTo(params.get('returnTo')) /* defaults to /dashboard */ , { replace: true })`.
  - On `result.kind === 'validation'` with `result.status === 409`: set `error = 'duplicate'`. Render alert: "An account with that email already exists. Try signing in instead." and a `<Link to="/login">` "Sign in instead." (FR-015).
  - On `result.kind === 'validation'` with `result.status === 400`: set `error = 'validation'`. Render a generic "Please fix the highlighted fields." alert; field errors come from the client-side `passwordCheck` (the server validation should typically match).
  - On `result.kind === 'transport'`: set `error = 'transport'`. Render "We couldn't reach TrackFlow. Please try again." (FR-015a).
  - Below the form, link back to sign-in: `<Link to="/login">Already have an account? Sign in.</Link>` (FR-012).
  - `<h1>` reads "Create your TrackFlow account."

  Acceptance: file exists; renders without errors; all alerts have `role="alert"`.

- [ ] T029 [US2] Register the `/register` route in `frontend/src/routes/AppRouter.tsx`. Add `{ path: '/register', element: <RegisterPage /> }` immediately after the `/login` entry in the route array. Import `RegisterPage`. Acceptance: navigating to `/register` while signed out renders the page; signing up routes to `/dashboard`.

- [ ] T030 [US2] Create `frontend/src/__tests__/auth/RegisterPage.test.tsx`. Cover: (a) renders the email and password fields and the password-policy bullet list when the password is non-empty; (b) submit button is disabled when password fails the policy; (c) on a successful submit (mocked `register` returning `ok`) the URL navigates to `/dashboard`; (d) on a 409 the alert text matches exactly "An account with that email already exists. Try signing in instead."; (e) on a transport error the alert text matches "We couldn't reach TrackFlow. Please try again.". Acceptance: 5 cases pass.

- [ ] T031 [US2] Create `frontend/src/__tests__/a11y/register.axe.test.tsx`. Same shape as T024 but for `<RegisterPage />`. Acceptance: zero violations.

**Checkpoint**: New users can self-onboard end-to-end.

---

## Phase 5: User Story 3 — Authenticated user navigates between section stubs (Priority: P2)

**Goal**: From the authenticated shell, clicking each of the six navigation items routes to the matching placeholder, with exactly one item highlighted at a time, and reloading any of those routes restores the same state. The mobile slide-in sidebar dismisses itself after navigation.

**Independent Test**: Sign in, click each of the six nav items, confirm URL, content, and active-item highlighting. Reload on one section route — same state. At a 360 px viewport, the sidebar slides in, you pick a section, it dismisses.

### Implementation for US3

- [ ] T032 [P] [US3] Create `frontend/src/pages/sections/TimeTrackerStub.tsx`. Same template as `DashboardStub` from T021 but: icon `Timer` from `lucide-react`; heading "Time Tracker"; paragraph "Time-tracking ships in Spec 002 — Time Tracker. This placeholder confirms the route resolves inside the authenticated shell." Acceptance: file exists; uses only locked tokens.
- [ ] T033 [P] [US3] Create `frontend/src/pages/sections/ProjectsStub.tsx`. Icon `FolderKanban`; heading "Projects & Clients"; paragraph mentions Spec 003.
- [ ] T034 [P] [US3] Create `frontend/src/pages/sections/ReportsStub.tsx`. Icon `FileBarChart2`; heading "Reports & Invoices"; paragraph mentions Spec 005.
- [ ] T035 [P] [US3] Create `frontend/src/pages/sections/TeamStub.tsx`. Icon `Users2`; heading "Team Management"; paragraph mentions Spec 006.
- [ ] T036 [P] [US3] Create `frontend/src/pages/sections/NotificationsStub.tsx`. Icon `Bell`; heading "Notifications"; paragraph: "A real notifications feed ships in a later spec. The badge will display real unread counts then; for now it stays empty."
- [ ] T037 [P] [US3] Create `frontend/src/pages/NotFoundStub.tsx`. Icon `Compass` (or another lucide icon); heading "Page not found"; paragraph "The page you were looking for doesn't exist. Use the navigation to get somewhere useful."
- [ ] T038 [US3] Edit `frontend/src/routes/AppRouter.tsx` to register the remaining five section routes and the catch-all. Inside the protected route children array, append: `{ path: 'time-tracker', element: <TimeTrackerStub /> }, { path: 'projects', element: <ProjectsStub /> }, { path: 'reports', element: <ReportsStub /> }, { path: 'team', element: <TeamStub /> }, { path: 'notifications', element: <NotificationsStub /> }`. Add a sibling protected route entry with `{ path: '*', element: <NotFoundStub /> }` so unknown protected paths render the in-shell 404. Import all six new components. Acceptance: clicking each nav item routes correctly; an unknown URL like `/wat` while signed in renders `NotFoundStub` inside the shell.
- [ ] T039 [US3] Create `frontend/src/__tests__/routes/ShellLayout.test.tsx`. Cover: (a) at `/dashboard`, the `NavigationItem[]` passed to `<AppShell>` has `isActive: true` exactly on Dashboard; (b) at `/projects`, only Projects & Clients is active; (c) at `/projects/123` (prefix match), Projects & Clients is still active (R-010); (d) at `/wat`, no item is active (`isActive === false` everywhere). Strategy: spy on the `<AppShell>` props by partially mocking `'../../../product-plan/shell/components'` with a stub that records `props.navigationItems` to a test variable. Acceptance: 4 cases pass.
- [ ] T040 [US3] Create `frontend/src/__tests__/a11y/sections.axe.test.tsx`. For each of the six section stubs and the `NotFoundStub`, render the component (wrapped in `<MemoryRouter>` and a minimal stand-in for the shell — a div with the page's `lang` attribute) and run the same axe scan as T024. Acceptance: each screen reports zero violations.

**Checkpoint**: Navigation is the spine the rest of Phase 1 depends on. After this checkpoint, US4 and US5 finish the spec.

---

## Phase 6: User Story 4 — Authenticated user signs out (Priority: P3)

**Goal**: From the user menu in the shell, clicking "Sign out" clears the session and routes to `/login`. Back-button navigation after sign-out does not leak into the authenticated shell.

**Independent Test**: While signed in, open the user menu, click "Sign out", confirm the URL is `/login`, confirm `trackflow.session.v1` is absent from `localStorage`, attempt the browser back button, confirm the page stays on `/login`.

### Implementation for US4

- [ ] T041 [US4] Verify `frontend/src/shell/ShellLayout.tsx` from T012 already wires `onLogout` to call `signOut()` and then `navigate('/login')`. If it does, this task is a no-op except to add an inline code comment `// FR-016 / FR-021` next to that handler. If the wiring is missing, add it now. Acceptance: clicking "Sign out" in a manual demo clears the localStorage key and routes to `/login` in one user gesture.
- [ ] T042 [US4] Create `frontend/src/__tests__/routes/signOut.test.tsx`. Render the shell wrapped in `<MemoryRouter initialEntries={['/dashboard']}>` with a pre-populated session in `localStorage`. Find the sign-out trigger by its accessible role/name and click. Assert: (a) `localStorage.getItem('trackflow.session.v1')` is `null` after the click; (b) the rendered URL location is `/login`. Use `userEvent.setup()`. Acceptance: both assertions pass.

**Checkpoint**: Sign-out is end-to-end safe.

---

## Phase 7: User Story 5 — Session persistence and expiry handled gracefully (Priority: P3)

**Goal**: Signed-in users stay signed in across browser reloads. When a session expires (locally detected, or the API returns 401 on a protected call), the user is routed back to `/login?returnTo=…` so they can resume after re-authenticating.

**Independent Test**: Reload while signed in → still signed in. Edit `expiresAt` in localStorage to the past → reload → redirected to `/login?returnTo=<the page>`. Sign in → returned to the original page.

### Implementation for US5

- [ ] T043 [US5] Confirm `frontend/src/auth/sessionStorage.ts` (T007) already implements the "expiresAt in the past → return null + clear" branch. If a test or code review reveals it doesn't, fix it now and re-run the sessionStorage tests from T017. Acceptance: T017 case (e) passes.
- [ ] T044 [US5] Extend `frontend/src/api/client.ts` (T010) with an exported helper `attachSessionInvalidator(onInvalidate: () => void)`. When the helper is registered, any `postJson`/`getJson` call that returns a 401 also invokes `onInvalidate()` once. Skeleton:

  ```ts
  let invalidator: (() => void) | null = null
  export function attachSessionInvalidator(fn: () => void) { invalidator = fn }
  // inside postJson/getJson:
  if (response.status === 401) { invalidator?.(); return { kind: 'credential', status: 401 } }
  ```

  Edit `frontend/src/auth/AuthContext.tsx` (T011) to call `attachSessionInvalidator(() => { clearSession(); setSession(null) })` inside a `useEffect` on mount. Acceptance: when a protected API call returns 401 after sign-in, the in-memory `session` becomes `null` and the localStorage key is removed.

- [ ] T045 [US5] Confirm that `ProtectedRoute.tsx` (T013) already encodes `location.pathname + location.search` into the `returnTo` query parameter when redirecting. If it doesn't, add it now. Acceptance: redirecting from `/projects?x=1` produces `/login?returnTo=%2Fprojects%3Fx%3D1`.
- [ ] T046 [US5] Create `frontend/src/__tests__/auth/sessionExpiry.test.tsx`. Cover three scenarios:
  - (a) **Reload-after-expiry**: write a session into `localStorage` with `expiresAt` in the past; render `<AppRouter>` (mock `BrowserRouter` with `<MemoryRouter initialEntries={['/projects']}>`); after the initial `AuthProvider` effect, assert the rendered URL is `/login?returnTo=%2Fprojects`.
  - (b) **Mid-session 401**: write a valid session; render the protected `/dashboard`; simulate a `fetch` mock returning 401 on a call to `/api/v1/whoami`; assert `localStorage.getItem('trackflow.session.v1')` is `null` afterward; assert the URL becomes `/login?returnTo=%2Fdashboard`.
  - (c) **Healthy reload**: write a valid future-dated session; render the protected `/dashboard`; assert the dashboard heading is in the DOM (no redirect).

  Acceptance: all three cases pass.

- [ ] T047 [US5] Edit `frontend/src/__tests__/a11y/allScreens.axe.test.tsx` (create this file if T024/T031/T040 chose to leave it un-consolidated) to assert WCAG 2.1 AA on the authenticated `ShellLayout` wrapping each section stub with a mock session, plus the in-shell `NotFoundStub`. The acceptance is one consolidated a11y file that runs every screen scan — combine if you wish, or keep one-per-screen; the SC-010 gate is that zero violations are emitted across all spec-introduced screens. Acceptance: `npm test` passes the a11y block end-to-end.

**Checkpoint**: All five user stories are independently demonstrable and the WCAG 2.1 AA gate is satisfied.

---

## Phase 8: Polish & Cross-Cutting Concerns

- [ ] T048 [P] Add an `.env.example` file to `frontend/.env.example` documenting `VITE_API_BASE_URL` (default `http://localhost:5141`). Acceptance: file exists; not git-ignored.
- [ ] T049 [P] Update `frontend/.gitignore` if needed to keep `frontend/.env` ignored while committing `frontend/.env.example`. Acceptance: `.env` is ignored, `.env.example` is tracked.
- [ ] T050 Confirm the Foundation `Cors:AllowedOrigins` list in `src/TrackFlow.API/appsettings.Development.json` includes `http://localhost:5173` (the Vite dev origin). If absent, add it to the local config only and open a note for the Foundation spec to be amended; **do not silently edit a Foundation contract** (A-009). Acceptance: from a clean `dotnet run`, the frontend sign-in form succeeds without a CORS error.
- [ ] T051 Append a line to the top of `CHANGELOG.md` (create it at the repo root if it does not exist): `- Spec 001 — Shell: authenticated shell, register/sign-in/sign-out, six section stubs, returnTo allow-list, WCAG 2.1 AA gate on CI.` Acceptance: file exists; the new line is the first non-heading bullet.
- [ ] T052 Update `ROADMAP.md` Spec 001 — Shell status from `☐ Not Started` to `✅ Complete` (line 90 of `ROADMAP.md`). Acceptance: the line reads `**Status:** ✅ Complete`.
- [ ] T053 Run the full quickstart demo end-to-end against a fresh `dotnet ef database update` + fresh frontend install. Walk through all 8 steps in `specs/002-shell/quickstart.md`. Acceptance: every step succeeds with no manual workarounds. If any step fails, do NOT close the spec — file a follow-up task.
- [ ] T054 Run `dotnet test` from the repo root and `npm test` from `frontend/`. Both must report zero failures and the a11y block must report zero violations. Acceptance: green on both.

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies. Run first.
- **Foundational (Phase 2)**: Depends on Phase 1. Blocks every user story.
- **US1 (Phase 3, P1)**: Depends on Foundational. Delivers the MVP slice.
- **US2 (Phase 4, P2)**: Depends on Foundational. Independent of US1 in code (different page file), but the demo flow assumes a registered account, which US2 makes self-serve.
- **US3 (Phase 5, P2)**: Depends on Foundational + the shell route from US1 (US3 adds the other five section routes to the same protected outlet).
- **US4 (Phase 6, P3)**: Depends on Foundational + US1 (uses the shell rendered by US1).
- **US5 (Phase 7, P3)**: Depends on Foundational + US1 (uses the sign-in flow as the redirect target).
- **Polish (Phase 8)**: Depends on every preceding phase.

### Within Each User Story

- Tests (where listed) MUST be written FIRST and verified to fail before the implementation that satisfies them lands.
- Pure modules before pages that import them.
- Pages before route registration.
- A11y test runs LAST inside each story.

### Parallel Opportunities

- All Setup tasks marked `[P]` (T004, T005, T006) run in parallel.
- Inside Foundational, T007–T011 may run in parallel (no shared file) BUT T011 (`AuthContext`) imports from T007 (`sessionStorage`) and T010 (`api/client`), so order them as `T007 || T010` first, then `T011`.
- Inside US3, the six stub pages (T032–T037) all run in parallel — different files, no shared state.
- Inside US1, T017–T019 (test files for different modules) run in parallel; same for the a11y test files in each user story.

---

## Parallel Example: User Story 3 stub pages

```bash
# Six stub files — run in any order, all independent
Task: "Create frontend/src/pages/sections/TimeTrackerStub.tsx"
Task: "Create frontend/src/pages/sections/ProjectsStub.tsx"
Task: "Create frontend/src/pages/sections/ReportsStub.tsx"
Task: "Create frontend/src/pages/sections/TeamStub.tsx"
Task: "Create frontend/src/pages/sections/NotificationsStub.tsx"
Task: "Create frontend/src/pages/NotFoundStub.tsx"
```

Each touches a different file. None depend on another. They can be done in a single batch.

---

## Implementation Strategy

### MVP First (User Story 1 only)

1. Complete Phase 1: Setup.
2. Complete Phase 2: Foundational.
3. Complete Phase 3: US1.
4. **Stop and validate**: walk the quickstart sign-in flow against a manually pre-seeded account.

The MVP at this point already demonstrates: shell + sign-in + protected routing + session persistence + active nav — every architectural piece is exercised.

### Incremental Delivery

1. Setup + Foundational + US1 → MVP demo (returning user sign-in path works).
2. Add US2 → registration self-serve.
3. Add US3 → every section route lights up.
4. Add US4 → sign-out + back-button safety.
5. Add US5 → reload-safe sessions and graceful expiry.
6. Polish → CHANGELOG, ROADMAP, CORS check, demo run.

### When to stop and ask

- If a task asks you to edit anything under `product-plan/`, **stop and ask** (Constitution VII; the only correct answer is "do not modify product-plan; revise the task instead").
- If a task implies a change to a Foundation contract (`specs/001-foundation/contracts/auth.yaml` or `whoami.yaml`), **stop and ask** (A-009; the fix lands in a Foundation amendment, not silently here).
- If the WCAG 2.1 AA gate fails on any screen, **fix the underlying violation** — do NOT relax the rule tags (Q4 decision).

---

## Notes

- `[P]` tasks = different files, no dependencies on incomplete tasks above them.
- `[Story]` label maps the task to a user story for traceability.
- Each user story finishes at a checkpoint that should be independently demoable.
- Tests in user-story phases SHOULD be written first and verified to fail; the spec calls for TDD discipline (Constitution VI).
- Commit after each task; the commit message MUST follow `[T###] <short description>` (Constitution / CLAUDE.md "One task = one commit").
- Avoid: vague tasks, two files in one task, cross-story coupling that breaks the "independently testable" promise on a user story.
