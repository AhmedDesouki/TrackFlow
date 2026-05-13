# Phase 1 Data Model: Spec 000 — Foundation

**Spec**: [spec.md](./spec.md) · **Plan**: [plan.md](./plan.md) · **Date**: 2026-05-13

Foundation introduces only the data shapes Identity needs plus the value-object contract every future entity will inherit. No business entities are modeled here — those land in Spec 002 onward.

---

## Domain layer (`TrackFlow.Domain`)

Domain owns the shape, not the persistence. EF Core configuration for these types lives in Infrastructure.

### Value Object: `Timestamps`

The contract every persistent entity in TrackFlow MUST embed (FR-009).

| Member | Type | Constraints / Rules |
|---|---|---|
| `CreatedAt` | `DateTimeOffset` | UTC. Set once at entity creation; never mutated. |
| `UpdatedAt` | `DateTimeOffset` | UTC. Updated on every change to the owning entity (FR-009). |
| `IsDeleted` | `bool` | `false` at creation. Flipped only via a `MarkDeleted(IClock)` method on the owning entity (soft-delete). |

**Invariants** (enforced in the constructor and `MarkDeleted` method):

- `CreatedAt.Offset == TimeSpan.Zero` (UTC only — local-time leak is a defect per Edge Cases).
- `UpdatedAt.Offset == TimeSpan.Zero`.
- `UpdatedAt >= CreatedAt`.
- Once `IsDeleted == true`, transitioning back to `false` is not allowed.

**Static factory**: `Timestamps.New(IClock clock)` → returns a `Timestamps` with both timestamps set to `clock.UtcNow` and `IsDeleted = false`. The clock is injected, not read from `DateTime.UtcNow` directly, so Application.Tests can deterministically verify time behavior.

### Abstraction: `IClock`

```text
TrackFlow.Domain.Common.IClock
└── DateTimeOffset UtcNow { get; }
```

- Lives in Domain because it is the abstraction; the implementation lives in Infrastructure.
- Application services depend on `IClock`, never on `DateTime.UtcNow` directly (Constitution III: depend on abstractions).

---

## Infrastructure layer (`TrackFlow.Infrastructure`)

### Persistence root: `TrackFlowDbContext`

- Inherits from `IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>`.
- Adds a single global query filter at the DbContext level: `entity => !entity.IsDeleted` for any entity that exposes an `IsDeleted` property. Foundation's only such entity is `ApplicationUser` (extended with `Timestamps` via shadow properties).
- Foundation has no DbSet additions beyond Identity's own (Users, Roles, Claims, Logins, RoleClaims, UserClaims, UserRoles, UserTokens).

### Entity: `ApplicationUser`

| Member | Type | Constraints / Rules |
|---|---|---|
| `Id` | `Guid` | Primary key. Inherited from `IdentityUser<Guid>`. Generated client-side at registration. |
| `Email` | `string` | Required, unique, max 256, lowercased on persistence. Inherited from `IdentityUser`. |
| `NormalizedEmail` | `string` | Auto-managed by Identity. |
| `PasswordHash` | `string` | Auto-managed by Identity per FR-026 policy. |
| `SecurityStamp` | `string` | Auto-managed by Identity. |
| `CreatedAt` | `DateTimeOffset` | UTC. Shadow-property mapped from `Timestamps.CreatedAt`. |
| `UpdatedAt` | `DateTimeOffset` | UTC. Shadow-property mapped from `Timestamps.UpdatedAt`. |
| `IsDeleted` | `bool` | Shadow-property mapped from `Timestamps.IsDeleted`. Filtered by the global query filter. |

**Relationships**: Identity-managed only (no Foundation-defined relations).

**Validation rules**:

- Email format validated by `EmailAddressAttribute` (FluentValidation rule in `RegisterRequestValidator`).
- Password validated by Identity per FR-026 (length ≥ 10, digit, lowercase).

**State transitions**:

- Created → Active (registration succeeds, `IsDeleted = false`)
- Active → Deleted (soft delete; `IsDeleted = true`, `UpdatedAt` refreshed)

Foundation does not yet expose any endpoint to delete a user. The schema and value-object contract are in place for Spec 007 to wire it up.

---

## Application layer (`TrackFlow.Application`)

DTOs are plain records. They serialize as camelCase JSON via the default `System.Text.Json` settings (FR-024 implied; aligns with Constitution V).

### `RegisterRequest`

| Field | Type | Validation (FluentValidation) |
|---|---|---|
| `email` | `string` | `NotEmpty`, `EmailAddress`, max length 256 |
| `password` | `string` | `NotEmpty`, min length 10, must contain at least one digit and one lowercase letter (mirrors FR-026 for fail-fast feedback before hitting Identity) |

### `LoginRequest`

| Field | Type | Validation |
|---|---|---|
| `email` | `string` | `NotEmpty`, `EmailAddress` |
| `password` | `string` | `NotEmpty` |

### `AuthResponse`

| Field | Type | Notes |
|---|---|---|
| `accessToken` | `string` | JWT, signed with the configured key, lifetime 8h (FR-025). |
| `tokenType` | `string` | Always `"Bearer"`. |
| `expiresAt` | `string` (ISO 8601 UTC) | `clock.UtcNow + 8h`. |
| `userId` | `string` (GUID) | Returned for client convenience. |
| `email` | `string` | Echo of the registered/logged-in email. |

### `WhoAmIResponse`

| Field | Type | Notes |
|---|---|---|
| `userId` | `string` (GUID) | Read from `ClaimsPrincipal` `NameIdentifier`. |
| `email` | `string` | Read from `ClaimsPrincipal` `Email` claim. |

### `HealthResponse`

| Field | Type | Notes |
|---|---|---|
| `status` | `string` | `"healthy"` or `"unhealthy"`. |
| `timestamp` | `string` (ISO 8601 UTC) | Result of `clock.UtcNow`. |
| `database` | `object` | `{ "connected": bool, "latencyMs": number }`. |

---

## Forward-compatibility notes (for later specs)

- Every entity added in Spec 002+ MUST embed `Timestamps` and route soft-delete through `MarkDeleted(IClock)`.
- Every entity added MUST have a `Guid Id` primary key. Identity-derived users already comply.
- The DbContext-level `IsDeleted = false` filter applies automatically to any entity that exposes `IsDeleted`; opt-out is via `IQueryable<T>.IgnoreQueryFilters()` per FR-010 (documented in `quickstart.md`).
- DTO names will follow the `product-plan/sections/*/types.ts` shapes verbatim (Constitution V) once Shell wires the first section.
