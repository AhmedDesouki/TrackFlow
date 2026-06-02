# Implementation Plan: Spec 001 — Shell

**Branch**: `002-shell` | **Date**: 2026-05-15 | **Spec**: [spec.md](./spec.md)
**Input**: Feature specification from `specs/002-shell/spec.md`

## Summary

Stand up the front door to TrackFlow: integrate the locked `AppShell`, `MainNav`, and `UserMenu` exports from `product-plan/shell/`, give every Phase 1 section a placeholder route inside that shell, and wire the frontend to the **existing** Foundation auth endpoints (`POST /api/v1/auth/register`, `POST /api/v1/auth/login`, `GET /api/v1/whoami`) so a real user can register, sign in, navigate between section stubs, and sign out. The session (access token + identity) lives in **browser localStorage** under a single dedicated key; protected routes are guarded by a wrapper that redirects unauthenticated visitors to `/login?returnTo=<allow-listed-path>`; sign-in/register transport failures surface as a single generic inline error with no automatic credential resubmission; every screen this spec introduces conforms to **WCAG 2.1 Level AA** verified by an automated check on CI and renders without horizontal scroll at **360 px** wide and above. The .NET backend is unchanged — this is a frontend-integration spec consuming contracts that Spec 000 already shipped.

## Technical Context

**Language/Version**: TypeScript 5.x on Node.js 22 LTS (frontend). The .NET 9 backend from Spec 000 is consumed unchanged; no new C# code in this spec.
**Primary Dependencies**: Adds **`react-router-dom` v6** for client-side routing, **Vitest** + `@testing-library/react` + `@testing-library/user-event` for component tests, **`vitest-axe`** for the WCAG 2.1 AA gate. Existing dependencies kept as-is: React 19, Tailwind v4, `@tailwindcss/vite`, the locked `product-plan/shell/components/*` imports (which already pull `lucide-react` via `MainNav.tsx`). No HTTP-client dependency added — native `fetch` is sufficient. No form-library dependency added — two-field forms use controlled React state.
**Storage**: No server-side schema changes. **Client-side persistence**: a single `localStorage` key (`trackflow.session.v1`) holds a JSON-serialized `{ accessToken, tokenType, userId, email, expiresAt }` payload; cleared on sign-out, expiry, or any 401 from a protected API call (FR-019, FR-020, FR-021).
**Testing**: Frontend Vitest unit/component tests for: protected-route guard, sign-in form, registration form, session-storage module, `returnTo` allow-list validator, and a `vitest-axe` accessibility assertion on each new screen. **No new backend tests** — Spec 000 already covers the auth and whoami endpoints with integration tests. The spec's working demo (quickstart.md) doubles as the end-to-end manual test.
**Target Platform**: Web — desktop Chromium/Firefox/Safari latest at typical SaaS breakpoints, plus mobile/tablet from 360 px viewport width upward (SC-008). Production deployment platform unchanged from Foundation (Linux server target eventually; Windows dev today).
**Project Type**: Web application — frontend integration on top of the existing Onion backend. The .NET solution layout is untouched.
**Performance Goals**: SC-001 (sign-in → authenticated shell in under 5 seconds end-to-end on typical broadband); SC-002 (registration → authenticated shell in under 30 seconds); SC-008 (sidebar overlay dismiss within 300 ms of navigation on mobile).
**Constraints**: Constitution VII — no edits to anything under `product-plan/`. Constitution VIII — no client-side business logic; the frontend only manages UI state and forwards credentials to the API. A-009 — no Foundation contract changes; frontend consumes `auth.yaml` and `whoami.yaml` from `specs/001-foundation/contracts/` as-is. Q1 clarification — session in `localStorage` only, not `sessionStorage`/in-memory/httpOnly cookie. Q2 clarification — return-route preservation is the `returnTo` query parameter with an internal-prefix allow-list. Q3 clarification — transport failure on credential submission shows a single generic inline error, no auto-retry, no client-side credential queue. Q4 clarification — WCAG 2.1 Level AA on every spec-introduced screen, gated by automated CI check. Q5 clarification — 360 px minimum supported viewport width with no horizontal scroll.
**Scale/Scope**: Single-tenant (no multi-tenancy until Spec 008). One human user per session. The shell adds **2 public routes** (`/login`, `/register`) + **6 protected placeholder routes** (`/dashboard`, `/time-tracker`, `/projects`, `/reports`, `/team`, `/notifications`) + a **not-found placeholder** rendered inside the authenticated shell. Approximately ~12 new TypeScript modules under `frontend/src/` (auth, routes, sections-placeholders, shell-wiring); no new .NET projects.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle | Check | Status |
|---|---|---|
| I. Onion / Clean Architecture | Does this feature require a new project? If yes, justify in Complexity Tracking. | ✅ Pass — no new .NET projects. Frontend isn't part of the .NET solution; its layout under `frontend/src/auth`, `frontend/src/routes`, `frontend/src/pages` is internal to the React app and orthogonal to the Onion layout. |
| II. Rich Domain Models | Are domain behaviors in the entity, not the service? Are value objects used for rich concepts? | ✅ Pass — no new domain entities. The frontend `Session` value-like object encapsulates token + identity + expiry on the client; it doesn't replace any server domain model. |
| III. SOLID + DI | No `new` for services. Per-layer extension methods register all dependencies. | ✅ Pass — backend untouched. On the frontend, the API client, session-storage module, and route guard are each single-responsibility modules wired by composition; React Context provides the auth state without coupling consumers to a concrete client. |
| IV. LINQ Projections | Mapping done at query level? No AutoMapper? No post-materialization mapping? | ✅ Pass — no new server queries introduced. |
| V. Data Shapes as Contracts | Does the DTO exactly match `product-plan/data-shapes/` or the section's `types.ts`? | ✅ Pass — the frontend consumes `AuthResponse` and `WhoAmIResponse` exactly as shipped in `specs/001-foundation/contracts/auth.yaml` and `whoami.yaml`. Property names stay camelCase; no shape mutation. The frontend's `Session` type is a direct projection of these contracts plus a derived `expiresAt: Date`. |
| VI. Test Discipline | Domain = unit (no mocks), Application = mocked unit, API = integration (real DB). | ✅ Pass — backend test discipline is unaffected. Frontend tests are Vitest component tests for UI behavior and `vitest-axe` for the accessibility gate; the spec's working demo verifies the end-to-end auth-to-shell flow against a running API + SQL Server (no mocked persistence). |
| VII. UI Locked | No new components invented. Sourcing only from `product-plan/shell/` and `product-plan/sections/`. | ⚠️ **Justified deviation — see Complexity Tracking #1.** `AppShell`, `MainNav`, and `UserMenu` are imported and used unchanged. Sign-in and registration pages are new screens *because the Design OS export does not include them*; they use only locked design tokens (violet/amber/slate) and the locked font stack (Space Grotesk / Inter / JetBrains Mono) and are not "components" under `product-plan/`. Section-placeholder pages are likewise auxiliary route content, not new section components. |
| VIII. API-First | GUID IDs, `UpdatedAt`, `IsDeleted` present? No client-side business logic? JWT stateless? | ✅ Pass — no client-side business logic introduced beyond UI state and form-level password-policy validation (mirrored from server policy in FR-013 to avoid round-trip rejections). JWT remains stateless. The session payload kept in `localStorage` is the existing `AuthResponse` payload, not a derived client-only identity. |

**Verdict**: All gates pass with one documented deviation (Constitution VII — auth screens). See Complexity Tracking below for the full rationale.

## Project Structure

### Documentation (this feature)

```text
specs/002-shell/
├── plan.md                  # This file (/speckit-plan output)
├── spec.md                  # Feature specification (with Clarifications session)
├── research.md              # Phase 0 output (this run)
├── data-model.md            # Phase 1 output (this run)
├── quickstart.md            # Phase 1 output (this run)
├── contracts/               # Phase 1 output (this run)
│   ├── README.md            # Pointer to Foundation contracts + new frontend-only contracts
│   ├── session-storage.md   # Client-side Session schema and lifecycle
│   ├── routes.md            # Public + protected route table and the returnTo allow-list
│   └── a11y-ci.md           # Automated WCAG 2.1 AA gate contract
├── checklists/
│   └── requirements.md      # Created by /speckit-specify
└── tasks.md                 # Phase 2 output (created by /speckit-tasks, NOT here)
```

### Source Code (repository root)

```text
TrackFlow/                                # repo root (monorepo) — unchanged at the .sln level
├── src/                                  # .NET backend — UNCHANGED in this spec
│   ├── TrackFlow.Domain/
│   ├── TrackFlow.Application/
│   ├── TrackFlow.Infrastructure/
│   └── TrackFlow.API/                    # Existing /api/v1/auth/* and /api/v1/whoami consumed as-is
│
├── tests/                                # .NET tests — UNCHANGED in this spec
│
├── frontend/                             # CHANGES CONCENTRATE HERE
│   ├── package.json                      # + react-router-dom, vitest, @testing-library/*, vitest-axe
│   ├── vite.config.ts                    # + vitest config (jsdom env, axe matcher setup)
│   ├── vitest.setup.ts                   # New — registers vitest-axe and RTL matchers
│   ├── index.html
│   └── src/
│       ├── main.tsx                      # Mounts <AppRouter/> instead of bare <App/>
│       ├── index.css                     # Existing Tailwind v4 entry
│       │
│       ├── api/
│       │   └── client.ts                 # Thin fetch wrapper that attaches Bearer token, handles 401
│       │
│       ├── auth/
│       │   ├── AuthContext.tsx           # React Context exposing { session, signIn, register, signOut }
│       │   ├── useAuth.ts                # Convenience hook
│       │   ├── sessionStorage.ts         # Get/set/clear the trackflow.session.v1 localStorage key
│       │   ├── passwordPolicy.ts         # Mirrors server policy (len≥10, digit, lowercase) — FR-013
│       │   └── returnTo.ts               # validateReturnTo(value): allow-list check, FR-018/FR-020
│       │
│       ├── routes/
│       │   ├── AppRouter.tsx             # BrowserRouter + route table
│       │   ├── ProtectedRoute.tsx        # Wraps protected routes; redirects to /login?returnTo=…
│       │   └── routeTable.ts             # NAV_ITEMS source of truth + protected-prefix allow-list
│       │
│       ├── shell/
│       │   └── ShellLayout.tsx           # Reads useLocation() → derives active NavigationItem → renders <AppShell>
│       │
│       ├── pages/
│       │   ├── auth/
│       │   │   ├── SignInPage.tsx        # Public route /login
│       │   │   └── RegisterPage.tsx      # Public route /register
│       │   ├── sections/
│       │   │   ├── DashboardStub.tsx
│       │   │   ├── TimeTrackerStub.tsx
│       │   │   ├── ProjectsStub.tsx
│       │   │   ├── ReportsStub.tsx
│       │   │   ├── TeamStub.tsx
│       │   │   └── NotificationsStub.tsx
│       │   └── NotFoundStub.tsx          # In-shell 404 for authenticated users
│       │
│       └── __tests__/                    # Vitest + RTL component tests
│           ├── auth/
│           │   ├── SignInPage.test.tsx           # Validates FR-014, FR-015a, FR-027, axe scan
│           │   ├── RegisterPage.test.tsx         # Validates FR-013, FR-015, axe scan
│           │   ├── returnTo.test.ts              # Allow-list rejects external URLs (FR-018)
│           │   └── sessionStorage.test.ts        # Round-trip + expiry handling (FR-019..21)
│           ├── routes/
│           │   ├── ProtectedRoute.test.tsx       # Redirect when no session (FR-017, FR-018)
│           │   └── ShellLayout.test.tsx          # Active nav derivation across all routes (FR-003, FR-006)
│           └── a11y/
│               └── allScreens.axe.test.tsx       # WCAG 2.1 AA gate for SC-010
│
└── product-plan/                         # READ-ONLY (Constitution VII) — UNCHANGED in this spec
```

**Structure Decision**: All file changes for this spec are inside `frontend/` (plus the spec documents in `specs/002-shell/`). The backend Onion layout is unchanged. The frontend layout introduces a small, role-named directory tree (`api/`, `auth/`, `routes/`, `shell/`, `pages/`) — each with a single responsibility — instead of a flat module dump, so the next milestone (`/speckit-tasks` and ultimately `/speckit-implement`) can attack one directory at a time and so future specs that add real section content slot into `pages/sections/` without rearranging the auth and shell scaffolding. `__tests__/` mirrors `src/` one level deep, which keeps Vitest discovery simple (the default glob `**/*.test.{ts,tsx}` matches without configuration).

## Complexity Tracking

> Fill ONLY if Constitution Check has violations that must be justified.

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|--------------------------------------|
| **#1 — New UI screens (`SignInPage`, `RegisterPage`, six section stubs, `NotFoundStub`) outside `product-plan/`** — surfaces a tension with Constitution Principle VII ("No new UI components may be invented outside of a dedicated UI refinement spec"). | The Design OS export ships the shell (`AppShell`, `MainNav`, `UserMenu`) but does **not** include authentication screens or section-content pages. The roadmap's Spec 001 — Shell deliverable explicitly requires "login, register, logout flows" and stubs for all five sections. Without these screens the spec cannot be demoed and Phase 1 is blocked. The screens are constrained to (a) the locked color tokens (violet/amber/slate), (b) the locked font stack (Space Grotesk / Inter / JetBrains Mono), (c) the locked `lucide-react` icon set, and (d) zero edits to anything under `product-plan/`. They are auxiliary route content, not new section components. | **Alternative A — "auth in a modal over the shell"**: rejected because an unauthenticated visitor must not see the shell at all (FR-017) — rendering the shell at all leaks navigation chrome and section names to a stranger. **Alternative B — "ship without auth UI, seed accounts manually"**: rejected because the roadmap deliverable explicitly requires the register/sign-in/sign-out flows for end users and the demo would be impossible. **Alternative C — "wait until Design OS exports auth screens"**: rejected because every spec from 002 onward depends on a working authenticated shell, so deferring blocks all Phase 1 work indefinitely. |

## Post-Design Re-evaluation

After Phase 1 (`research.md`, `data-model.md`, `contracts/`, `quickstart.md`) was generated, the Constitution Check above was re-evaluated:

- **Principle V** remains compliant: `contracts/session-storage.md` documents the client `Session` shape strictly as a projection of `AuthResponse` (Foundation `auth.yaml`) plus a derived `expiresAt: Date`. No properties added, none renamed.
- **Principle VII** deviation #1 is unchanged and remains the only deviation in this spec. The Phase 1 design did not introduce additional UI components beyond those listed (auth pages, section stubs, in-shell 404). The shell, navigation, and user-menu components are referenced by import path only — no copies, no forks, no edits.
- **Principle VIII** remains compliant: the only computation on the client is form-level password-policy mirroring (FR-013) and active-nav-item derivation (a pure function of the current URL). Both are UI-state concerns, not business logic.
- **Q3 clarification (transport failure)** propagated into `contracts/routes.md` as a documented post-condition on the `/login` and `/register` flows: the API client returns a typed `TransportError` distinct from a `CredentialError`, and the pages render the generic message without auto-retry.
- **A-009** (no Foundation contract changes) verified by inspection: nothing in `contracts/` modifies or re-declares the Foundation contracts; the README under `contracts/` links to them.

No new violations were introduced during design. Plan is ready for `/speckit-tasks`.
