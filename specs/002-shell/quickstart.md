# Quickstart: Spec 001 — Shell

**Spec**: [spec.md](./spec.md) · **Plan**: [plan.md](./plan.md) · **Date**: 2026-05-15

This document is both the developer onboarding script for Spec 001 and the manual end-to-end demo that closes the spec. By the end of this walkthrough you have signed in, navigated every section stub, signed out, hit the `returnTo` allow-list, simulated a session expiry, and watched the WCAG 2.1 AA gate pass on CI.

---

## Prerequisites

| Tool                | Version                       | Already required by Spec 000? |
| ------------------- | ----------------------------- | ----------------------------- |
| Git                 | any recent                    | yes                           |
| .NET SDK            | 9.0 or newer                  | yes                           |
| Node.js             | 22 LTS or newer               | yes                           |
| SQL Server          | 2019+ (LocalDB acceptable)    | yes                           |
| `dotnet-ef`         | matches SDK                   | yes                           |
| A modern browser    | latest Chromium/Firefox/Safari | new for this spec (for the demo) |

The Foundation prerequisites are unchanged. This spec adds no new external tooling.

---

## One-time setup after pulling this branch

```text
git checkout 002-shell
cd frontend
npm install                            # picks up react-router-dom, vitest, @testing-library/*, vitest-axe
cd ..
```

If the .NET solution hasn't been built since you last pulled, run:

```text
dotnet restore
dotnet ef database update --project src/TrackFlow.Infrastructure --startup-project src/TrackFlow.API
```

---

## Run the stack

Two terminals.

### Terminal 1 — backend

```text
dotnet run --project src/TrackFlow.API
```

The API serves on `http://localhost:5141` and `https://localhost:7128` (per `launchSettings.json`). Confirm with:

```text
curl http://localhost:5141/api/v1/health
```

### Terminal 2 — frontend

```text
cd frontend
npm run dev
```

Vite serves on `http://localhost:5173`. Open that URL in a browser. An unauthenticated visit should redirect to `http://localhost:5173/login`.

> If the browser shows a CORS error in DevTools when the sign-in form submits, the running API's `Cors:AllowedOrigins` list does not yet include `http://localhost:5173`. That fix lands in the Foundation spec, not this one (A-009). Add the origin to your local `appsettings.Development.json` for now and open an amendment to `specs/001-foundation/` if production needs the same update.

---

## End-to-end demo (the spec's working demo)

The demo walks every user story and every clarification. It is the same script the spec authors run when closing `/speckit-implement`.

### 1. Register a new account (US2, FR-011..FR-013, FR-015)

1. From the sign-in page, follow the **"Create account"** link.
2. Enter an unused email (e.g., `demo+spec001@example.com`) and a password that is **9 characters**. The form should refuse to submit and show field errors that mention length, digit, and lowercase requirements (FR-013).
3. Change the password to `swift-river-7` (10 chars, has digit, has lowercase). Submit.
4. The authenticated shell appears on `/dashboard`, with `demo+spec001` shown as the display name in the lower-left user menu (R-011, FR-005).
5. Open DevTools → Application → Local Storage → `http://localhost:5173`. The key `trackflow.session.v1` is present; its value matches the contract in `contracts/session-storage.md`.

### 2. Navigate every section stub (US3, FR-006, FR-003)

1. Click each navigation item in order: Time Tracker, Projects & Clients, Reports & Invoices, Team Management, Notifications, Dashboard.
2. Confirm each click changes the URL (`/time-tracker`, `/projects`, etc.), swaps the main content area to the named placeholder, and highlights exactly the clicked item.
3. Reload the browser on `/team`. The same placeholder reappears with Team Management still active (FR-019 + active-nav restoration).

### 3. Active nav on a deep link (R-010)

1. Manually navigate to `http://localhost:5173/projects/anything-here` in the URL bar.
2. The **NotFoundStub is not** shown — `ProjectsStub` is shown because the `/projects` prefix matches.
3. The Projects & Clients item remains highlighted.

### 4. Sign out (US4, FR-016, FR-021)

1. Click the user menu in the lower-left. The popover opens upward.
2. Click **"Sign out"**.
3. The browser routes to `/login`. The `trackflow.session.v1` key is gone from `localStorage`.
4. Use the browser back button. The sign-in page reappears — there is no leak back into the authenticated shell (US4 AC2).

### 5. `returnTo` happy path and allow-list (FR-018, R-005)

1. While signed out, paste `http://localhost:5173/projects` into the URL bar. You land on `/login?returnTo=/projects`.
2. Sign in with the account created in step 1. After sign-in, the browser navigates to `/projects` (not `/dashboard`).
3. Sign out again. Paste `http://localhost:5173/login?returnTo=https://evil.example/`. The URL is *not* discarded by the router, but after a successful sign-in the browser navigates to `/dashboard` instead — the allow-list discarded the external host (R-005 rule 5).

### 6. Session expiry handling (US5 AC2, FR-020)

To exercise this without waiting 8 hours:

1. In DevTools → Application → Local Storage, edit the `trackflow.session.v1` value and set `expiresAt` to a past ISO timestamp (e.g., `"2020-01-01T00:00:00Z"`).
2. Reload the page. You are routed to `/login` with `?returnTo=<the page you were on>` in the URL.
3. Sign in. You return to the page you were on before the simulated expiry.

### 7. Transport-failure UX (Q3, FR-015a)

1. Open DevTools → Network panel → set "Offline".
2. Sign out and attempt to sign in.
3. A single inline message appears above the form: "We couldn't reach TrackFlow. Please try again." The submit button is re-enabled.
4. No automatic retry occurs (verifiable by leaving the page open offline for a minute — no further requests are issued).

### 8. Mobile viewport (Q5, SC-008, FR-004)

1. Open DevTools → Toggle device toolbar → set viewport to **360 × 800**.
2. Confirm: no horizontal scrollbar on any page (sign-in, register, dashboard stub, time-tracker stub, projects stub, reports stub, team stub, notifications stub, the in-shell 404).
3. The sidebar is hidden; a hamburger appears in the top bar. Tap it, pick a section, and confirm the sidebar dismisses itself.

---

## Run the test gates

A single command runs both the spec's unit/component tests and the WCAG 2.1 AA gate:

```text
cd frontend
npm test
```

Expected output includes:

- Vitest summary with **all** tests passing.
- A passing block named `a11y / allScreens.axe.test.tsx` with **0 violations** across every spec-introduced screen (SC-010).

If `npm test` exits non-zero, the spec is NOT done. Common failure causes and fixes are listed in the spec's `Edge Cases` and `Functional Requirements` sections; do not paper over a11y violations by relaxing the rule tags (that would amend the Q4 decision).

---

## Closing the spec

Per CLAUDE.md and Constitution Workflow, the spec ends when:

1. The eight-step demo above completes without manual workarounds.
2. `npm test` is green.
3. `dotnet test` is green (Foundation tests still pass — sanity check that nothing in this spec accidentally amended a Foundation contract).
4. A CHANGELOG line is appended: `Spec 001 — Shell: authenticated shell, register/sign-in/sign-out, six section stubs, returnTo allow-list, WCAG 2.1 AA gate on CI.`

If any step fails, the failure goes into the next task list, not into a relaxation of the spec.
