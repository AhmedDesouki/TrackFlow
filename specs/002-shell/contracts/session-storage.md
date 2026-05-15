# Contract: Client Session Storage

**Spec**: [../spec.md](../spec.md) — Q1 clarification, A-003, FR-019, FR-020, FR-021

## Storage location

- **Mechanism**: `window.localStorage`.
- **Key**: `trackflow.session.v1` (exactly this string; the `.v1` suffix is part of the key and will be bumped by a future spec, not changed here).
- **Value encoding**: UTF-8 JSON string, single top-level object.

## Stored object schema

| Field         | JSON type | Required | Constraint                                                           |
| ------------- | --------- | -------- | -------------------------------------------------------------------- |
| `accessToken` | string    | yes      | Non-empty. The exact value returned by the API (`AuthResponse.accessToken`). |
| `tokenType`   | string    | yes      | MUST equal `"Bearer"`. Any other value invalidates the stored session. |
| `userId`      | string    | yes      | UUID string from the API.                                            |
| `email`       | string    | yes      | Email address from the API.                                          |
| `expiresAt`   | string    | yes      | ISO 8601 UTC timestamp, as returned verbatim by the API (e.g. `"2026-05-15T22:00:00Z"`). |

### Example stored value

```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "tokenType": "Bearer",
  "userId": "9b3a1f2c-7b1d-4a13-9b30-7f1a2c3d4e5f",
  "email": "alice@example.com",
  "expiresAt": "2026-05-15T22:00:00Z"
}
```

## Operations (`frontend/src/auth/sessionStorage.ts`)

| Operation     | Trigger                                                              | Behavior                                                                                                              |
| ------------- | -------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------- |
| `read()`      | App mount (`AuthProvider` initial effect)                            | Reads the key. If absent → return `null`. If present and valid → return parsed object with `expiresAt` rehydrated as a `Date`. If present and invalid (malformed JSON, missing required field, `tokenType` not `"Bearer"`, `expiresAt` in the past) → call `clear()` and return `null`. |
| `write(s)`    | `signIn` or `register` returns `ok`                                  | Serializes the `Session` (with `expiresAt.toISOString()`) and writes the key.                                          |
| `clear()`    | Explicit `signOut()`, 401 from a protected API call, or detected expiry | Calls `localStorage.removeItem("trackflow.session.v1")`.                                                              |

## Failure modes (testable)

| Scenario                                              | Required behavior                                                                       | Backed by   |
| ----------------------------------------------------- | --------------------------------------------------------------------------------------- | ----------- |
| Reload while signed in within `expiresAt`             | `read()` returns the prior `Session`; user lands inside the authenticated shell.        | FR-019, SC-005 |
| Reload after `expiresAt` is in the past               | `read()` returns `null` and clears the key; route guard redirects to `/login`.          | FR-020      |
| API call returns HTTP 401 mid-session                 | API client invokes `clear()`; provider sets `session` to `null`; guard redirects with `returnTo`. | FR-020, SC-006 |
| User explicitly signs out                             | `clear()` called; `localStorage` is empty for this key in every tab afterwards.         | FR-021, SC-007 |
| Stored JSON is malformed (DevTools edit, version skew) | `read()` treats as absent — clears and returns `null`.                                  | implicit defense |

## Out of scope for this spec

- Refresh-token rotation, secure-cookie variants, automatic token renewal — deferred to **Spec 007 — Auth Hardening**.
- Synchronous cross-tab session invalidation via `window.addEventListener('storage', …)` — nice-to-have; can be added in Spec 007 alongside refresh tokens.
- Encryption-at-rest of the token — see `research.md` R-004 alternatives section; the right fix is the httpOnly-cookie + refresh-token model in Spec 007.
