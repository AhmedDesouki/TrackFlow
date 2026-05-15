# Contract: Automated WCAG 2.1 AA Gate

**Spec**: [../spec.md](../spec.md) — Q4 clarification, FR-026a, SC-010, R-007

## Scope

Every screen introduced by this spec MUST pass an automated accessibility check tagged with the WCAG 2.1 Level A and AA rule sets. The check runs as part of `npm test` and the build MUST fail on any new violation. The screens in scope are:

| Screen                          | Authenticated state for the check  |
| ------------------------------- | ---------------------------------- |
| `SignInPage`                    | no session                         |
| `RegisterPage`                  | no session                         |
| Authenticated shell (`ShellLayout` wrapping a mock outlet) | session present (mock) |
| `DashboardStub`                 | session present                    |
| `TimeTrackerStub`               | session present                    |
| `ProjectsStub`                  | session present                    |
| `ReportsStub`                   | session present                    |
| `TeamStub`                      | session present                    |
| `NotificationsStub`             | session present                    |
| `NotFoundStub`                  | session present                    |

## Tooling

- `vitest-axe` (which wraps `axe-core`) is the implementation.
- Configured with the rule tags: `wcag2a`, `wcag2aa`, `wcag21a`, `wcag21aa`.
- No other rule tags are enabled in this spec (rules outside WCAG 2.1 AA — Best Practice, Experimental, etc. — are out of scope and MUST NOT block the build).

## Test invocation

A single test file `frontend/src/__tests__/a11y/allScreens.axe.test.tsx` renders each screen with `@testing-library/react` and asserts:

```ts
const { container } = render(<ScreenUnderTest />)
const results = await axe(container, {
  runOnly: {
    type: 'tag',
    values: ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa'],
  },
})
expect(results).toHaveNoViolations()
```

## Pass / fail criteria

- **Pass**: `results.violations.length === 0`.
- **Fail**: any one or more violations. The CI log MUST include the violated rule id, the impact level, and the failing element(s) so the fix can be made without re-running locally to reproduce.

## CI wiring

- `npm test` MUST run this file as part of the standard test pass (no separate command or job).
- The `package.json` script `test` is whatever Vitest's default invocation is (e.g., `vitest run`). The CI workflow MUST NOT skip this test file.

## Out of scope

- Manual screen-reader testing (NVDA / JAWS / VoiceOver) — recommended for the spec's working demo but not gated by this contract.
- Color-contrast validation against the locked design tokens — `axe-core` already covers the WCAG 2.1 AA contrast rules at the component level; broader design-token audits are a Design OS concern (Constitution VII).
- Higher conformance levels (AAA) — explicitly not required (Q4).
