# Phase 0 Research: Spec 001 — Shell

**Spec**: [spec.md](./spec.md) · **Plan**: [plan.md](./plan.md) · **Date**: 2026-05-15

The spec and constitution lock the broad surface: React 18+ (actually React 19 today), TypeScript, Tailwind v4, the `product-plan/shell/` exports, the existing Foundation auth contracts, JWT bearer with no refresh token until Spec 007, `localStorage` for the session (Clarifications Q1), the `returnTo` query parameter with an allow-list (Q2), generic transport-failure UX (Q3), WCAG 2.1 AA on CI (Q4), and a 360 px minimum viewport (Q5). This research resolves the narrow choices the spec didn't pin: which router, which test stack, which a11y check, which session-encoding patterns.

No `NEEDS CLARIFICATION` markers remain in the spec.

---

## R-001: Client-side router

- **Decision**: `react-router-dom` v6 (`createBrowserRouter` / `<RouterProvider>` API), pinned in `frontend/package.json`.
- **Rationale**: It is the de-facto routing library for React SPAs, ships first-class TypeScript types, has built-in support for nested routes (which `ShellLayout` uses to wrap every protected route in `<AppShell>` without duplicating the wrapper at every leaf), and supports `useNavigate` / `useLocation` hooks that the protected-route guard needs to read the current path and to construct the `?returnTo=…` query parameter. The v6 data-router API also gives a single place to register loaders later if Spec 002+ wants pre-fetching.
- **Alternatives considered**:
  - **TanStack Router** — rejected for Phase 1: introduces a larger learning curve, full type-safe URL params we don't yet need, and pulls a heavier dependency. Reconsider once Phase 3 introduces React Native (where it has no role anyway).
  - **Wouter** — rejected: smaller surface but no first-class nested-route layout primitive, which would force the shell wrapper into every leaf component.
  - **Hand-rolled `popstate` + `useState` router** — rejected: would re-implement nested routes, redirect, and history-state preservation from scratch with no testing benefit.

## R-002: Auth state distribution

- **Decision**: A single `<AuthProvider>` React Context at the top of `<AppRouter>`. The context value is `{ session, signIn, register, signOut, isLoading }`. Consumers use a tiny `useAuth()` hook. Initial state is read synchronously from `localStorage` on mount.
- **Rationale**: For Phase 1 there is exactly one consumer surface (route guard + user menu + auth pages); Context is sufficient and adds no dependency. The provider hides the storage and HTTP-client implementation behind a stable interface, so swapping `localStorage` for `AsyncStorage` (React Native, Phase 3) or for a refresh-token flow (Spec 007) becomes a one-file change.
- **Alternatives considered**:
  - **Zustand / Jotai / Redux Toolkit** — rejected: overkill for a single auth slice. Adopt when Phase 1 sections start sharing non-auth state across the tree.
  - **Prop drilling** — rejected: every protected page (and the user menu inside `MainNav`) would need the session, and the shell components from `product-plan/` don't accept it as a prop — they accept the derived `user` and an `onLogout` callback, which is what the provider supplies.

## R-003: HTTP client

- **Decision**: Native `fetch` wrapped in `frontend/src/api/client.ts`. The wrapper attaches `Authorization: Bearer <accessToken>` when a session exists, deserializes JSON, and translates failures into a typed discriminated union (`SuccessResult | CredentialError | TransportError | ValidationError`).
- **Rationale**: Two endpoints (`/auth/register`, `/auth/login`) plus one protected endpoint (`/whoami`) and an eventual section workload do not justify pulling in axios. `fetch` is on every supported browser; abort handling and timeouts are achievable with `AbortController`. A thin wrapper keeps every call DRY and gives one place to enforce Q3 (transport failures → `TransportError`, not auto-retry).
- **Alternatives considered**:
  - **axios** — rejected: extra dependency for marginal benefit at this scale; can revisit in a later spec if request/response interceptors become numerous.
  - **TanStack Query** — rejected for this spec: only three endpoints; cache invalidation and background re-fetch concerns belong in Spec 004 (Dashboard) where aggregate reads matter.

## R-004: Session storage encoding and lifecycle

- **Decision**: One `localStorage` key, `trackflow.session.v1`. Value is JSON-encoded `{ accessToken: string, tokenType: "Bearer", userId: string, email: string, expiresAt: string /* ISO 8601 UTC */ }` — a 1:1 projection of the Foundation `AuthResponse` payload. Versioned with `.v1` so a future schema change (Spec 007 refresh tokens) can bump to `.v2` without colliding with stale data. Read on app mount; written on successful sign-in or registration; deleted on sign-out, on 401 from any protected API call, and when `expiresAt` is in the past relative to `Date.now()`.
- **Rationale**: A single key + JSON keeps debugging simple (DevTools → Application → Local Storage shows the whole session at a glance), avoids `localStorage`'s 5 MB-ish quota concerns (Phase 1 payload is well under 1 KB), and lets us atomically clear the session by calling `localStorage.removeItem` once.
- **Alternatives considered**:
  - **Multiple keys (one per field)** — rejected: invites torn-write states where some fields update and others don't, especially in a future tab-sync scenario.
  - **`sessionStorage`** — rejected by Q1 (would force re-auth after tab close).
  - **In-memory only with silent re-auth** — rejected by Q1 (would force re-auth after reload).
  - **Encryption-at-rest of the token in `localStorage`** — rejected: any key needed to decrypt would also live in JS and would be reachable to the same XSS attacker. The right hardening (httpOnly cookie + refresh-token rotation) belongs to Spec 007.

## R-005: `returnTo` allow-list semantics

- **Decision**: `validateReturnTo(value: string | null): string` returns a safe internal path. The function (a) requires a leading `/`, (b) rejects any URL containing a scheme (`http:`, `javascript:`, `data:`, `//host`, etc.), (c) requires the path's first segment to be one of `dashboard`, `time-tracker`, `projects`, `reports`, `team`, `notifications`. Anything else collapses to the default `/dashboard`.
- **Rationale**: This blocks the classic open-redirect attack (`/login?returnTo=https://evil.example/`) while keeping deep links inside the app shareable. Pinning the allow-list to the same six prefixes as `NAV_ITEMS` means future sections add their prefix in one place (`frontend/src/routes/routeTable.ts`) when Spec 002+ ships them.
- **Alternatives considered**:
  - **Regex on the value alone** — rejected: harder to read, more prone to ReDoS and bypasses (`/dashboard@evil.example`). Explicit parsing + allow-list is auditable.
  - **No validation, trust the value** — rejected: would expose users to phishing via crafted sign-in links.

## R-006: Test framework

- **Decision**: **Vitest** + `@testing-library/react` + `@testing-library/user-event`, configured via `vite.config.ts` `test` block with `environment: 'jsdom'` and `setupFiles: ['./vitest.setup.ts']`.
- **Rationale**: Vitest shares Vite's transform pipeline (no separate Babel/TS config), runs an order of magnitude faster than Jest on the Vite stack, and the API is Jest-compatible (`describe`/`it`/`expect`). Testing Library is the canonical accessibility-first React-component testing surface and integrates cleanly with `vitest-axe` (R-007).
- **Alternatives considered**:
  - **Jest + ts-jest** — rejected: duplicates the Vite TS pipeline, increases setup surface, runs noticeably slower.
  - **Playwright Component Testing** — rejected for this spec: heavier dependency and full browser launch; reconsider for end-to-end smoke tests in a later spec.

## R-007: Automated WCAG 2.1 AA gate

- **Decision**: `vitest-axe` (which wraps `axe-core`) invoked from a single Vitest test file `__tests__/a11y/allScreens.axe.test.tsx`. The test renders each spec-introduced screen (sign-in, registration, dashboard stub, time-tracker stub, projects stub, reports stub, team stub, notifications stub, in-shell 404, authenticated shell with mock session) and asserts `expect(await axe(container)).toHaveNoViolations()` with `axe-core` configured to the `wcag2a, wcag2aa, wcag21a, wcag21aa` rule tags.
- **Rationale**: `axe-core` is the same engine browser DevTools and most enterprise compliance audits use; configuring the rule tags pins the assertion to the Q4-decided level (2.1 AA) without dragging in unrelated rule sets. Running it under Vitest means the same `npm test` invocation that gates merge gates a11y, so SC-010 is genuinely enforced rather than aspirational.
- **Alternatives considered**:
  - **`@axe-core/playwright`** — rejected for this spec: would require a full Playwright install just for a11y assertions; deferred to a later spec if true browser-runtime a11y differences from jsdom start to matter.
  - **Manual checklist** — rejected by Q4 (not automated, not CI-gated).
  - **Pa11y CLI** — rejected: separate runner, separate report format, separate CI step; `vitest-axe` keeps it in-band.

## R-008: Form handling

- **Decision**: Two-field forms (`SignInPage`, `RegisterPage`) use plain React controlled state (`useState` per field, a single `useReducer` for submit/error/loading). No form-library dependency.
- **Rationale**: For two fields and one submit, a form library is dead weight. The state machine is small enough to keep in the component without leaking into a shared abstraction.
- **Alternatives considered**:
  - **React Hook Form** — rejected: powerful, but adds a dependency we don't need until Spec 002 introduces longer forms (timer description, project budgets) that warrant it.
  - **Formik** — rejected for the same reason; also unmaintained as a general-purpose default.

## R-009: Password policy mirroring (FR-013)

- **Decision**: A single pure function `validatePassword(value: string): { ok: boolean; reasons: string[] }` in `frontend/src/auth/passwordPolicy.ts`. Rules mirror the Foundation `R-005` decision exactly: length ≥ 10, ≥ 1 digit, ≥ 1 lowercase letter; no uppercase, no special-character requirement. The registration form invokes this on every keystroke and on submit, surfacing reason strings as field errors. The Foundation server policy remains authoritative — a server rejection still surfaces as a normal validation error.
- **Rationale**: Mirroring on the client gives users immediate feedback without a round-trip; sourcing the rules from one named module makes Spec 007 (when policy tightens) a one-file edit.
- **Alternatives considered**:
  - **Submit-and-rely-on-server-rejection only** — rejected: bad UX; the field-level errors in spec AC US2/2 require client-side checks.
  - **Re-deriving the policy from a server endpoint** — rejected: adds a network round-trip for a fixed Phase 1 policy; not worth the complexity until policy becomes per-tenant in Spec 008.

## R-010: Active-nav derivation

- **Decision**: A pure function `deriveActiveItem(pathname: string, navItems: NavigationItem[]): NavigationItem | undefined` matches the **first segment** of the pathname (e.g., `/projects/123/budget` resolves to the `Projects & Clients` item via the `/projects` prefix). The `ShellLayout` component passes the resulting `NavigationItem[]` (with exactly one `isActive: true`) to `<AppShell>`.
- **Rationale**: Prefix matching keeps deep-link routes correctly highlighted as future specs introduce nested URLs (e.g., `/projects/:id`). The function is pure → trivially unit-testable (`__tests__/routes/ShellLayout.test.tsx`).
- **Alternatives considered**:
  - **Exact pathname match** — rejected: would lose the active highlight as soon as Spec 003 introduces `/projects/:id`.
  - **Using `react-router`'s `<NavLink>` directly** — rejected: would require modifying `MainNav.tsx` (forbidden by Constitution VII). The shell components accept `isActive` on each item, so we set it from the derived value before calling them.

## R-011: Identity-display fallback when no `name` is available

- **Decision**: The `<UserMenu>` props accept `{ name: string; email?: string; avatarUrl?: string }`. Until profile editing exists, the auth provider passes `{ name: email.split('@')[0], email }` for any authenticated user. This is centralized in `AuthContext` so a future "profile" spec can replace `name` with the actual `displayName` field in one place.
- **Rationale**: The Foundation `WhoAmIResponse` only returns `userId` and `email`. The user menu must never display "Guest" for an authenticated user (FR-005). Deriving a label from the email is industry-standard until a real display name is captured.
- **Alternatives considered**:
  - **Show the full email as the "name"** — rejected: works but reads awkwardly in tight spaces (the menu chrome is narrow at 360 px viewports).
  - **Force a "first name" prompt at registration** — rejected: would require a Foundation contract change (forbidden by A-009).

## R-012: Section-stub content style

- **Decision**: Each section stub is a single in-shell page with the section's title in Space Grotesk, a one-paragraph "this section ships in Spec NNN — XXX" sentence in Inter, and a small `lucide-react` icon matching the navigation entry. No interactive controls beyond what the shell already provides. Same template across all six stubs (`pages/sections/_StubTemplate.tsx`).
- **Rationale**: Stubs are placeholders, not features. A consistent template means future specs replace one file at a time without each section's stub becoming an unintentional design baseline.
- **Alternatives considered**:
  - **Empty pages** — rejected: visually broken; users would think a section failed to load.
  - **Roadmap-link rich stubs** — rejected: drifts from "minimal placeholder" and could go stale as the roadmap evolves.

## R-013: Sign-out via the locked `<UserMenu>`

- **Decision**: The locked `<UserMenu>` exposes `onLogout: () => void`. The `AuthProvider` passes a `signOut` function down through `ShellLayout` that (a) calls `sessionStorage.clear()` for the `trackflow.session.v1` key, (b) sets the in-memory session to `null`, (c) navigates to `/login` via `react-router`'s `useNavigate()`. No server call (no token revocation endpoint exists until Spec 007).
- **Rationale**: Matches FR-016 / FR-021. Keeps the shell components unchanged. The navigation happens from inside the provider/router context so deep imports aren't necessary.
- **Alternatives considered**:
  - **Hard `window.location.assign('/login')`** — rejected: loses router state, causes a full page reload, breaks the active-nav demo flow.
  - **Server-side revocation** — deferred to Spec 007 with refresh-token rotation.
