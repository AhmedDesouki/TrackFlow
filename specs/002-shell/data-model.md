# Phase 1 Data Model: Spec 001 — Shell

**Spec**: [spec.md](./spec.md) · **Plan**: [plan.md](./plan.md) · **Research**: [research.md](./research.md) · **Date**: 2026-05-15

This spec introduces **no server-side entities**. The Foundation spec already shipped `ApplicationUser` (Identity-managed, GUID PK, `Timestamps` value object). All shapes below are **client-side TypeScript types** that this spec adds under `frontend/src/`.

---

## 1. Session (client-only)

The local representation of an authenticated user. Held in React Context, persisted in `localStorage` (R-004), surfaced to consumers via `useAuth()`.

| Field         | Type                | Required | Source                                  | Notes                                                                                  |
| ------------- | ------------------- | -------- | --------------------------------------- | -------------------------------------------------------------------------------------- |
| `accessToken` | `string`            | yes      | Foundation `AuthResponse.accessToken`   | Bearer JWT. Sent in the `Authorization: Bearer <accessToken>` header on every protected call. |
| `tokenType`   | `"Bearer"`          | yes      | Foundation `AuthResponse.tokenType`     | Literal-typed; the API only issues Bearer.                                             |
| `userId`      | `string` (UUID)     | yes      | Foundation `AuthResponse.userId`        | GUID; identity of the authenticated user.                                              |
| `email`       | `string` (email)    | yes      | Foundation `AuthResponse.email`         | Used to derive the display name in the user menu (R-011).                              |
| `expiresAt`   | `Date`              | yes      | `new Date(AuthResponse.expiresAt)`      | Stored in `localStorage` as the ISO 8601 UTC string from the API; rehydrated to `Date` on load. |

**Type sketch**:

```ts
// frontend/src/auth/AuthContext.tsx
export interface Session {
  accessToken: string
  tokenType: 'Bearer'
  userId: string
  email: string
  expiresAt: Date
}
```

**Invariants** (enforced in `sessionStorage.ts`):

- `accessToken` and `userId` are non-empty strings.
- `tokenType === 'Bearer'`. Any other value means a stored session was tampered with → clear and force re-auth.
- `expiresAt` is a valid `Date` in the future at load time. If in the past at any read, the session is considered expired and cleared immediately (FR-020).

**Lifecycle**:

1. **Created** on a successful response from `POST /api/v1/auth/login` or `/api/v1/auth/register`.
2. **Persisted** to `localStorage` under the key `trackflow.session.v1` as a JSON object (the API's `expiresAt` ISO string is stored verbatim; the rehydrated form uses `Date`).
3. **Read** on app mount (`AuthProvider` constructor effect) and on every `useAuth()` consumer render via Context.
4. **Cleared** on any of:
   - Explicit user action (`signOut()`) — FR-016, FR-021.
   - `expiresAt <= now` detected at any read — FR-020.
   - Any 401 returned from a protected API call — FR-020.

**Forward compatibility**: The key suffix `.v1` reserves room for a Spec 007 refresh-token schema (`.v2`). When that ships, the load code reads both keys, migrates `.v1` content into `.v2` once, deletes `.v1`.

---

## 2. NavigationItem (client-only, derived)

Already exported by `product-plan/shell/components/AppShell.tsx` as `NavigationItem`. This spec uses the exported type unchanged; nothing new is declared.

```ts
// product-plan/shell/components/AppShell.tsx — for reference (READ-ONLY, not modified)
export interface NavigationItem {
  label: string
  href: string
  isActive?: boolean
  badge?: number
}
```

The spec's *source-of-truth* navigation array lives in `frontend/src/routes/routeTable.ts`:

```ts
export const NAV_ITEMS_BASE: ReadonlyArray<Omit<NavigationItem, 'isActive'>> = [
  { label: 'Dashboard',           href: '/dashboard'      },
  { label: 'Time Tracker',        href: '/time-tracker'   },
  { label: 'Projects & Clients',  href: '/projects'       },
  { label: 'Reports & Invoices',  href: '/reports'        },
  { label: 'Team Management',     href: '/team'           },
  { label: 'Notifications',       href: '/notifications'  },
]
```

`ShellLayout` derives the final `NavigationItem[]` by calling `deriveActiveItem(pathname, NAV_ITEMS_BASE)` (R-010) and setting `isActive: true` on exactly one entry before handing the array to `<AppShell>`.

**Invariants**:

- Exactly one item has `isActive: true` at any time the shell is rendered (FR-003).
- `badge` is omitted (or `0`) for every item in this spec — the design's hard-coded "3" on Notifications is NOT shipped (FR-024).

---

## 3. ReturnTo path (client-only, validated)

Type alias for the validated form of the `?returnTo=` query parameter (R-005, FR-018, FR-020).

```ts
// frontend/src/auth/returnTo.ts
export type SafeReturnTo = `/${'dashboard' | 'time-tracker' | 'projects' | 'reports' | 'team' | 'notifications'}${string}`

export function validateReturnTo(raw: string | null): SafeReturnTo | '/dashboard'
```

**Rules**:

- Must start with `/`.
- Must NOT contain `:`, `//`, or `.` immediately after the leading `/` (blocks `javascript:`, protocol-relative URLs, and `.git`-style sneaks).
- First path segment must be in the allow-list (`dashboard`, `time-tracker`, `projects`, `reports`, `team`, `notifications`).
- Any failure → return `/dashboard`.

The allow-list is sourced from the same `NAV_ITEMS_BASE` constants so it cannot drift when later specs add sections.

---

## 4. API result discriminated union (client-only)

Returned by `api/client.ts` for every call (R-003). Lets call sites pattern-match without sprinkling try/catch across the codebase.

```ts
// frontend/src/api/client.ts
export type ApiResult<T> =
  | { kind: 'ok';         value: T }
  | { kind: 'credential'; status: 401 }                          // FR-014: opaque credential failure
  | { kind: 'validation'; status: 400 | 409; errors: ProblemDetails['errors']; problem: ProblemDetails }
  | { kind: 'transport';  reason: 'offline' | 'timeout' | 'server-error' }   // FR-015a, Q3
```

- The `credential` variant maps to **HTTP 401** from `/auth/login` only — the page renders the generic "incorrect email or password" message without distinguishing the two cases (FR-014).
- The `validation` variant maps to **400** (server password-policy failure that slipped past the client mirror, or other field validation) and **409** (duplicate email at registration, FR-015). The `errors` field is the RFC 7807 map from `auth.yaml`.
- The `transport` variant maps to **fetch network errors**, **aborted requests**, and **5xx** responses (Q3, FR-015a). The page renders the generic "We couldn't reach TrackFlow" message and re-enables submit. No auto-retry.
- The `ok` variant carries the parsed `AuthResponse` or `WhoAmIResponse` typed body.

`ProblemDetails` is the existing schema in `specs/001-foundation/contracts/auth.yaml` and is re-used as-is.

---

## 5. AuthContext value (client-only)

Surface that `useAuth()` returns. Stable across renders.

```ts
// frontend/src/auth/AuthContext.tsx
export interface AuthContextValue {
  session: Session | null
  isLoading: boolean   // true during initial localStorage rehydration
  signIn: (email: string, password: string) => Promise<ApiResult<Session>>
  register: (email: string, password: string) => Promise<ApiResult<Session>>
  signOut: () => void
}
```

- `signIn` and `register` accept the raw credentials, call the API client, and on `ok` write to `sessionStorage` + update the in-memory `session`.
- `signOut` is synchronous: clear `localStorage`, set `session` to `null`. The caller (the user-menu sign-out handler in `ShellLayout`) navigates to `/login` afterwards via `useNavigate()`.

---

## 6. No server schema changes

For completeness — to satisfy A-009 and the Constitution Check (Phase 1 Principle V):

- `ApplicationUser` (Foundation): **unchanged**.
- `Timestamps` (Foundation Domain value object): **unchanged**.
- EF Core migrations: **none added**.
- `appsettings.json` / `appsettings.Development.json`: **no edits required** — Foundation's CORS allow-list already permits the Vite dev origin and the JWT options already validate at startup.
- `/api/v1/auth/register`, `/api/v1/auth/login`, `/api/v1/whoami`: **shapes unchanged**.

A single CORS-policy review step is included in the implementation phase to confirm the running Foundation API's `Cors:AllowedOrigins` list includes the Vite dev origin (`http://localhost:5173`) and the configured production frontend origin; if it doesn't, the change is recorded under the Foundation spec, not this one (A-009).
