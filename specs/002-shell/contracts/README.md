# Contracts: Spec 001 — Shell

**Spec**: [../spec.md](../spec.md) · **Plan**: [../plan.md](../plan.md) · **Date**: 2026-05-15

This spec introduces **no new HTTP endpoints** (A-009). It consumes the Foundation endpoints unchanged. The contracts documented under this folder are the *frontend-only* schemas the implementation must honor.

## Inherited contracts (Foundation — DO NOT MODIFY)

These remain the source of truth for the API surface this spec consumes:

| Contract                                                                  | Used by this spec for         |
| ------------------------------------------------------------------------- | ----------------------------- |
| [`specs/001-foundation/contracts/auth.yaml`](../../001-foundation/contracts/auth.yaml)       | `POST /api/v1/auth/register`, `POST /api/v1/auth/login` |
| [`specs/001-foundation/contracts/whoami.yaml`](../../001-foundation/contracts/whoami.yaml)   | `GET /api/v1/whoami`          |
| [`specs/001-foundation/contracts/health.yaml`](../../001-foundation/contracts/health.yaml)   | Not consumed by this spec; here for completeness |

If a defect in any of those shapes is discovered while implementing this spec, the fix lands in `specs/001-foundation/` and the Foundation spec is amended; this spec does NOT silently extend them.

## New (client-only) contracts in this spec

| Contract                                       | Purpose                                                                                                          |
| ---------------------------------------------- | ---------------------------------------------------------------------------------------------------------------- |
| [`session-storage.md`](./session-storage.md)   | The `localStorage` key, its JSON schema, and the read/write/clear lifecycle for the `Session` payload (Q1, R-004). |
| [`routes.md`](./routes.md)                     | The public + protected route table, the active-nav derivation rule, and the `returnTo` query-parameter contract (Q2, R-005, R-010). |
| [`a11y-ci.md`](./a11y-ci.md)                   | The automated WCAG 2.1 AA gate: which screens, which rule-set tags, what counts as a failure (Q4, SC-010). |
