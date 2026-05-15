# Feature Specification: Spec 001 — Shell

**Feature Branch**: `002-shell`
**Created**: 2026-05-15
**Status**: Draft
**Input**: User description: "Phase 1 — MVP Foundation Spec 001 — Shell ONLY"
**Roadmap reference**: `ROADMAP.md` → Phase 1 → Spec 001 — Shell
**Source instructions**: `product-plan/instructions/incremental/01-shell.md`, `product-plan/shell/README.md`

## Clarifications

### Session 2026-05-15

- Q: Where should the session (access token + identity) be persisted on the client so it survives a browser reload and tab close within the session lifetime? → A: Browser **localStorage**. XSS exposure is mitigated by the Content Security Policy and the no-third-party-scripts posture; refresh-token rotation and secure-cookie variants are scheduled for Spec 007 — Auth Hardening, not retrofitted here.
- Q: How is the originally requested route preserved across the sign-in redirect (FR-018, FR-020)? → A: Encoded as a **`returnTo` query parameter** on the sign-in URL (e.g., `/login?returnTo=/projects/123`). The value MUST be validated against an allow-list of internal route prefixes before navigation; any external URL, absolute URL, or non-matching path MUST be discarded and replaced with the default landing route (`/dashboard`). This produces shareable, refresh-safe deep links and is reused identically for the sign-out → sign-in re-entry path.
- Q: What does the user see when a sign-in or registration submission fails because the API is unreachable or returns a 5xx (i.e., no credential decision was made by the server)? → A: A **single generic inline error** ("We couldn't reach TrackFlow. Please try again.") is shown above the form, the submit control is re-enabled, and the user retries manually. There is NO automatic retry (silent re-submission of credentials is an anti-pattern under account-lockout policies) and NO client-side queue of unsent credentials. Credential-rejection failures and duplicate-email failures remain governed by FR-014 and FR-015 and MUST NOT be confused with this transport-failure state.
- Q: What accessibility conformance bar do the screens introduced by this spec (sign-in, registration, shell-wrapped placeholders) MUST meet? → A: **WCAG 2.1 Level AA**, verified by an automated accessibility check on CI for those screens. This becomes the testable bar for FR-025 / FR-026 and a precondition for the spec's working demo.
- Q: What is the smallest supported viewport width on which every screen introduced by this spec MUST render without horizontal scroll? → A: **360 px** (modern Android baseline). The responsive-test matrix for this spec runs at 360 px, an intermediate width, and a desktop width; horizontal scroll at 360 px or above on any spec-introduced screen is a defect.

## User Scenarios & Testing *(mandatory)*

> The "users" for this spec are end users of TrackFlow — freelancers, agency members, and remote workers — encountering the product for the first time and on every subsequent session. The shell is the persistent chrome that wraps every section, and the auth flows are the front door to that chrome. Until this spec ships, no later section (Time Tracker, Projects, Dashboard, Reports, Team) has anywhere to live in the product.

### User Story 1 — Returning user signs in and lands inside the authenticated shell (Priority: P1)

A user who already has a TrackFlow account opens the application, enters their email and password on the sign-in page, and is taken straight to the authenticated shell. They see their identity displayed in the user menu in the lower-left and the sidebar navigation listing the five product sections plus Notifications. The dashboard route is the default landing destination.

**Why this priority**: This is the minimal end-to-end slice that proves the entire spec works. It exercises the public sign-in route, the API auth call, persistent session storage, the protected-route guard, the shell rendering with real identity data, and the default landing route — all in a single demo. With only this story implemented, every existing user can already reach the authenticated product.

**Independent Test**: With a previously registered account, navigate to the application root while signed out, complete the sign-in form, and confirm the authenticated shell renders with the user's identity in the user menu and Dashboard highlighted as the active navigation item.

**Acceptance Scenarios**:

1. **Given** an unauthenticated visitor and a registered account, **When** the visitor submits valid credentials on the sign-in page, **Then** the application stores the session, navigates to the dashboard route, and renders the authenticated shell with the user's identity in the user menu.
2. **Given** the sign-in page is open, **When** the user submits invalid credentials, **Then** an inline error message appears that does NOT reveal whether the email exists or the password is wrong, and no session is established.
3a. **Given** the sign-in page is open and the API is unreachable or returns a 5xx, **When** the user submits credentials, **Then** a single generic transport-error message appears above the form, the submit control is re-enabled for a manual retry, and no automatic retry is performed.
3. **Given** an unauthenticated visitor, **When** they enter any URL that maps to a protected route (e.g., `/dashboard`, `/time-tracker`), **Then** they are redirected to the sign-in page with the requested route encoded as a `returnTo` query parameter (validated against an internal-route allow-list) and, after a successful sign-in, returned to that route.

---

### User Story 2 — New user registers and reaches the authenticated shell (Priority: P2)

A first-time visitor without an account follows a "Create account" link from the sign-in page, supplies an email and password on the registration page, and is taken directly into the authenticated shell. They do not need to sign in again after registering.

**Why this priority**: The product cannot acquire its first user without a working registration flow. Once US1 demonstrates the shell, US2 is the second piece every later spec depends on — without it, only pre-seeded accounts could use the product.

**Independent Test**: With a fresh email address, complete the registration form and confirm the authenticated shell renders without an intermediate sign-in step.

**Acceptance Scenarios**:

1. **Given** an unauthenticated visitor on the sign-in page, **When** they follow the "Create account" link and submit a valid registration form, **Then** the new account is created, a session is established, and the authenticated shell renders on the dashboard route.
2. **Given** the registration page, **When** the user submits a password that does not meet the policy (minimum length 10, at least one digit and one lowercase letter), **Then** field-level validation messages appear, the form is not submitted, and no account is created.
3. **Given** the registration page, **When** the user submits an email that is already registered, **Then** the user sees a clear inline error suggesting they sign in instead, and no duplicate account is created.

---

### User Story 3 — Authenticated user navigates between section stubs (Priority: P2)

An authenticated user clicks each item in the sidebar navigation — Dashboard, Time Tracker, Projects & Clients, Reports & Invoices, Team Management, and Notifications — and sees the corresponding placeholder page render in the main content area while the sidebar remains visible and the clicked item is highlighted as active.

**Why this priority**: Routing is the contract every later Phase 1 spec consumes. Until each route resolves to its own placeholder page, no later spec has a home for its UI. Highlighting the active navigation item is also the only way the shell signals where the user is in the product.

**Independent Test**: From inside the authenticated shell, click each of the six navigation items in turn and confirm the URL updates, the content area swaps to a placeholder that names the section, and the clicked item is rendered in the active state.

**Acceptance Scenarios**:

1. **Given** the authenticated shell is rendered, **When** the user clicks a navigation item, **Then** the URL updates to the documented route for that section, the main content area renders that section's placeholder page, and the clicked item is the only one rendered in the active visual state.
2. **Given** the user is on any section route, **When** they reload the browser, **Then** the same section's placeholder renders again with the matching navigation item still in the active state.
3. **Given** the user is on a viewport at the smallest supported width, **When** they tap the navigation toggle, **Then** the sidebar slides in over a dimmed backdrop, the user can pick a section, and the sidebar dismisses itself after navigation.

---

### User Story 4 — Authenticated user signs out (Priority: P3)

An authenticated user opens the user menu from the lower-left of the sidebar and chooses "Sign out". Their session is cleared and they are returned to the sign-in page.

**Why this priority**: Sign-out is part of the Phase 1 deliverable and is required for shared-device safety, but the product is usable for a full session even if sign-out is missing on day one. It depends on US1 (sign-in must exist).

**Independent Test**: With an authenticated session, open the user menu, click "Sign out", confirm the application returns to the sign-in page, and verify that attempting to navigate back to any protected route requires signing in again.

**Acceptance Scenarios**:

1. **Given** an authenticated user, **When** they open the user menu and choose "Sign out", **Then** the stored session is cleared and the application navigates to the sign-in page.
2. **Given** the user has just signed out, **When** they use the browser's back button or directly type any protected URL, **Then** they are taken to the sign-in page rather than the authenticated shell.

---

### User Story 5 — Session persistence and expiry are handled gracefully (Priority: P3)

A signed-in user can reload the browser or close and reopen the tab and find themselves still signed in for the lifetime of their session. When the session expires, the next interaction that requires authentication returns them to the sign-in page without losing their place in the URL.

**Why this priority**: Without persistence, users would re-authenticate on every reload, making the product feel broken even though all functional pieces work. Expiry handling prevents the user from being stuck in a confusing state where the UI thinks they're signed in but the API rejects every call.

**Independent Test**: Sign in, navigate to a section stub, reload the browser, and confirm the same authenticated state renders. Then simulate or wait for an expired session and confirm the next protected interaction routes back to the sign-in page with the original target URL preserved.

**Acceptance Scenarios**:

1. **Given** an authenticated user, **When** they reload the browser or reopen the tab within the session lifetime, **Then** the authenticated shell renders without prompting for credentials.
2. **Given** an authenticated session whose access token has expired or been invalidated, **When** the next protected API call is attempted, **Then** the application clears the local session and routes to the sign-in page with the originally requested route encoded as the `returnTo` query parameter, so the user can be returned there after re-authentication.
3. **Given** any browser tab where the user explicitly signed out, **When** that tab or another tab opened to the application reads its own session state, **Then** no stale session remains and a fresh sign-in is required.

### Edge Cases

- **Locked design tokens**: The shell, navigation, and user menu MUST render with the exact violet/amber/slate token palette and the Space Grotesk / Inter / JetBrains Mono font stack. Any deviation is a defect against Constitution Principle VII.
- **Auth pages without a Design OS export**: The sign-in and registration pages are not part of the Design OS export. They MUST be built using the same locked color tokens and font stack so they feel like part of the product, even though they are not "sections" in the navigation.
- **Identity display when no profile is available**: The Foundation API returns only the user's email and identifier. Until a profile-editing feature exists, the user menu MUST display the email and a derived label (e.g., the portion before the "@") so the menu never reads "Guest" for a real, signed-in account.
- **Notifications navigation item**: Notifications is a sidebar destination in the locked design. Its route MUST render a placeholder page. The unread-count badge MUST display zero (or be hidden) until a notifications feature exists; the design's hard-coded "3" placeholder MUST NOT be shipped as if it were real.
- **Active navigation state**: Exactly one navigation item MUST be in the active state at any time, and that item MUST correspond to the current route. Refreshing the browser on a section route MUST preserve the same active state.
- **Sidebar collapse behavior**: On viewports below the desktop breakpoint, the sidebar MUST be hidden by default and must open as a slide-in overlay. After navigating, the overlay MUST dismiss itself; tapping the dimmed backdrop MUST also dismiss it.
- **Unknown / mistyped routes**: A signed-in user who navigates to an unknown URL MUST land on a not-found placeholder that still renders inside the authenticated shell (sidebar visible, no protection bypass). An unauthenticated visitor who hits an unknown URL MUST be sent to the sign-in page.
- **Password policy alignment**: The registration form MUST enforce the same policy the API enforces (minimum length 10, at least one digit and one lowercase letter, no required uppercase or special character) so users never receive a server-side rejection for a constraint that the form did not warn about.
- **No information leak on failed sign-in**: A failed sign-in attempt MUST NOT reveal whether the email exists or the password is wrong (matches the Foundation auth contract, Spec 000 US2 AC3).
- **Transport failure on credential submission**: When the sign-in or registration API call fails because the server is unreachable, times out, or returns a 5xx, the user MUST see a generic transport-error inline message distinct from the credential-rejection and duplicate-email messages. The credential payload MUST NOT be auto-resent, queued, or cached on the client.

## Requirements *(mandatory)*

### Functional Requirements

**Application shell rendering**

- **FR-001**: The authenticated application MUST render inside a persistent shell composed of the exported `AppShell`, `MainNav`, and `UserMenu` components from `product-plan/shell/components/`. No new shell-level UI components may be invented.
- **FR-002**: The shell MUST display the six navigation destinations in this order: Dashboard, Time Tracker, Projects & Clients, Reports & Invoices, Team Management, Notifications.
- **FR-003**: The currently active navigation item MUST be visually distinguished using the exported active-state styling, and exactly one item MUST be in the active state at any time.
- **FR-004**: The shell MUST adapt to viewport width per the exported design: a static sidebar on desktop and a slide-in overlay (triggered by a top-bar toggle) on tablet and mobile viewports. Every screen introduced by this spec — sign-in, registration, and every shell-wrapped placeholder route — MUST render without horizontal scroll at a viewport width of 360 px and above.
- **FR-005**: The user menu in the lower-left of the sidebar MUST display the signed-in user's identity. Until a profile-editing feature exists, the menu MUST display the user's email and derive a display name from it (e.g., the substring before "@"); it MUST NOT display the literal string "Guest" for an authenticated user.

**Routing for Phase 1 sections**

- **FR-006**: The application MUST expose protected client-side routes for every Phase 1 section: `/dashboard`, `/time-tracker`, `/projects`, `/reports`, `/team`, and `/notifications`.
- **FR-007**: Each protected route MUST render a placeholder page inside the authenticated shell, named after the section it represents, until that section's own spec is implemented.
- **FR-008**: The application's root path (`/`) MUST resolve to the dashboard route for authenticated users and to the sign-in page for unauthenticated visitors.
- **FR-009**: An unknown URL for an authenticated user MUST render a not-found placeholder inside the shell. An unknown URL for an unauthenticated visitor MUST redirect to the sign-in page.

**Authentication: sign-in, registration, and sign-out**

- **FR-010**: The application MUST expose a public sign-in page that accepts an email and password and exchanges them for a session via the Foundation auth contract.
- **FR-011**: The application MUST expose a public registration page that accepts an email and password, creates a new account via the Foundation auth contract, and signs the user in without requiring an additional sign-in step.
- **FR-012**: The sign-in and registration pages MUST be reachable from each other via clearly labelled links ("Create account" from sign-in; "Sign in" from registration).
- **FR-013**: The registration form MUST enforce the same password policy the API enforces (minimum length 10, at least one digit, at least one lowercase letter) at the field level before submission.
- **FR-014**: Sign-in failures MUST display a single generic message that does not disclose whether the email exists or the password is wrong.
- **FR-015**: Registration failures arising from a duplicate email MUST display a clear, non-blocking inline message that suggests signing in instead.
- **FR-015a**: When a sign-in or registration submission fails for transport reasons — the API is unreachable, the request times out, or the server returns a 5xx response — the application MUST display a single generic inline error above the form (e.g., "We couldn't reach TrackFlow. Please try again."), re-enable the submit control, and leave the user to retry manually. The application MUST NOT automatically retry credential submissions and MUST NOT persist or queue unsent credentials anywhere on the client.
- **FR-016**: The user menu MUST expose a "Sign out" action that clears the local session and routes to the sign-in page.

**Session and route protection**

- **FR-017**: Every section route (`/dashboard`, `/time-tracker`, `/projects`, `/reports`, `/team`, `/notifications`) MUST be protected: an unauthenticated visitor MUST be redirected to the sign-in page before the page renders.
- **FR-018**: When an unauthenticated visitor is redirected to the sign-in page from a protected route, the application MUST encode the originally requested route as a `returnTo` query parameter on the sign-in URL (e.g., `/login?returnTo=/projects/123`) and, after a successful sign-in, MUST navigate the user to that route. The `returnTo` value MUST be validated against an allow-list of internal route prefixes; any value that is not an internal application route (absolute URL, external host, path outside the allow-list) MUST be discarded and the user routed to the default landing route (`/dashboard`).
- **FR-019**: The application MUST persist the session locally so that reloading the browser, closing the tab, or reopening the tab within the session lifetime keeps the user signed in without prompting for credentials again.
- **FR-020**: When the session expires or is rejected by the API (e.g., HTTP 401), the application MUST clear the local session and route to the sign-in page with the originally requested route encoded as the `returnTo` query parameter (subject to the same allow-list validation as FR-018) so the user can be returned there after re-authentication.
- **FR-021**: The session MUST be cleared from local persistence at sign-out so that opening the application in any tab afterwards requires a fresh sign-in.

**Design system fidelity**

- **FR-022**: All authenticated and unauthenticated pages introduced by this spec MUST use only the locked TrackFlow color tokens (`violet` primary, `amber` secondary, `slate` neutral) and the locked font stack (Space Grotesk for headings and UI, Inter for body, JetBrains Mono for numbers and code).
- **FR-023**: Iconography in the shell MUST use the existing `lucide-react` icon set; no other icon library may be added.
- **FR-024**: The notification badge surface in the sidebar MUST display zero or be hidden until a real notifications feature is added in a later spec; the Design OS placeholder count MUST NOT be shipped as if it were live data.

**Accessibility and feedback**

- **FR-025**: The mobile navigation toggle button MUST be operable with both a pointing device and a keyboard, and the slide-in sidebar MUST be dismissable by clicking the backdrop, by triggering a navigation, or by an explicit close affordance.
- **FR-026**: All form fields on the sign-in and registration pages MUST have visible labels and announce validation errors so they are perceivable to assistive technology.
- **FR-026a**: Every screen introduced by this spec — sign-in, registration, and any shell-wrapped placeholder route (Dashboard, Time Tracker, Projects & Clients, Reports & Invoices, Team Management, Notifications, plus the not-found placeholder) — MUST conform to **WCAG 2.1 Level AA**. Conformance MUST be verified by an automated accessibility check that runs on continuous integration for these screens; the build MUST fail on any new Level AA violation introduced by this spec.
- **FR-027**: Long-running sign-in or registration submissions MUST display a non-blocking progress indicator on the submit control, and the submit control MUST be disabled while the request is in flight.

**Constitutional compliance**

- **FR-028**: No business logic introduced by this spec may live client-side beyond what is required to manage UI state and to call the API; computation of identity, validation of credentials, and session issuance MUST remain server-side.
- **FR-029**: The shell, navigation, and user-menu components imported from `product-plan/` MUST NOT be modified in this spec. Modifications to those files are forbidden by Constitution Principle VII.

### Key Entities

This spec introduces no new server-side entities. It is a frontend integration spec that consumes the identity entities established in Spec 000 — Foundation:

- **Session**: A locally held representation of an authenticated user, derived from the Foundation auth response. It carries the access token, the user's identifier, the user's email (used for the display name), and the moment the access token expires. The session is cleared on sign-out, on expiry, and on any API rejection that indicates the token is no longer valid.
- **Navigation Item**: A label + route pair that the sidebar renders. Phase 1 ships exactly six: Dashboard, Time Tracker, Projects & Clients, Reports & Invoices, Team Management, and Notifications. The active item is derived from the current route.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A user with a registered account can complete the sign-in flow and reach the authenticated shell in under 5 seconds end-to-end on a typical broadband connection.
- **SC-002**: A first-time visitor can complete registration and arrive inside the authenticated shell in under 30 seconds, with no additional sign-in step required after registration.
- **SC-003**: 100% of the six navigation destinations resolve to a placeholder page inside the shell, with the active item correctly highlighted on every route, including after a browser reload.
- **SC-004**: 100% of attempts to access a protected route while signed out redirect to the sign-in page; 0% expose any authenticated content prior to authentication completing.
- **SC-005**: A user who reloads the browser or closes and reopens the tab within their session lifetime remains signed in 100% of the time without re-entering credentials.
- **SC-006**: An expired or rejected session triggers a redirect to the sign-in page on the next protected interaction in 100% of cases, and the originally requested route is preserved and returned to after re-authentication.
- **SC-007**: A signed-out user has zero persisted credentials, access tokens, or identity data remaining in the browser; opening the application afterwards in any tab requires a fresh sign-in.
- **SC-008**: The shell renders correctly across the supported viewport range from **360 px** wide up through desktop, with no horizontal scroll on any spec-introduced screen and the slide-in sidebar dismissing itself within 300 ms of any navigation on mobile.
- **SC-009**: No new component files are added under `product-plan/shell/` or `product-plan/sections/`; all shell rendering uses the existing exported components unchanged.
- **SC-010**: Every screen introduced by this spec passes an automated WCAG 2.1 Level AA accessibility check on CI with zero new Level AA violations.

## Assumptions

- **A-001**: The sign-in and registration pages are NOT part of the Design OS export and may be constructed within this spec. They MUST use only the locked color tokens and font stack; the constitutional ban on inventing new UI components applies to shell and section components, not to auxiliary auth route pages.
- **A-002**: The application uses a standard client-side router with browser history support; no specific router library is mandated by this spec.
- **A-003**: The session is persisted in browser **localStorage** under a single dedicated key. It is written on successful sign-in or registration, read on application startup (to rehydrate the authenticated state across reload and tab reopen), and deleted on explicit sign-out, on session expiry, and on any API rejection that invalidates the token. The application MUST NOT use `sessionStorage`, in-memory-only retention, or an httpOnly cookie for the session in this spec; those alternatives are either out of scope (cookie would require amending the Foundation auth contract — see A-009) or would violate FR-019. This choice is forward-compatible with React Native's `AsyncStorage` in a future phase. Hardening (rotating refresh tokens, secure cookie variants, etc.) is explicitly deferred to Spec 007 — Auth Hardening.
- **A-004**: The Foundation auth response returns only `userId`, `email`, `accessToken`, `tokenType`, and `expiresAt`. The user menu displays the email and a derived label (substring before "@") as the display name; profile editing and a dedicated `name` field are deferred to a later spec.
- **A-005**: The Notifications navigation item exists because the locked design includes it. Its route renders a placeholder; no notifications feature is implemented in this spec, and the unread-count badge stays at zero (or hidden) until a future spec ships the feature.
- **A-006**: The default landing route after sign-in or registration is `/dashboard`, per `product-plan/shell/README.md` ("Dashboard — Default home view").
- **A-007**: Section placeholder pages are static. Each one names its section and states that the feature is implemented in a later spec. They MUST render inside the shell so users see the navigation chrome from the moment they sign in.
- **A-008**: Email verification, password reset, "remember me", and two-factor flows are deferred to Spec 007 — Auth Hardening, per `ROADMAP.md`. They are explicitly out of scope here.
- **A-009**: No new HTTP endpoints are introduced by this spec. The frontend consumes the existing Foundation endpoints (`/api/v1/auth/register`, `/api/v1/auth/login`, `/api/v1/whoami`) as defined in `specs/001-foundation/contracts/auth.yaml` and `whoami.yaml`. If anything in this spec requires changes to those contracts, the Foundation spec is amended first; this spec does not silently extend them.
- **A-010**: Tests for this spec follow `product-plan/sections/*/tests.md` discipline once those sections ship. For the shell itself, "tests" means: at least one frontend test of the route guard, navigation activation, and sign-out flow, plus a backend integration test against the existing auth controller's contract surface (already present from Spec 000) re-verified end-to-end through the frontend during the spec's working demo.
