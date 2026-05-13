# Quickstart: Spec 000 — Foundation

**Spec**: [spec.md](./spec.md) · **Plan**: [plan.md](./plan.md) · **Date**: 2026-05-13

This document satisfies FR-023 and SC-001: a new developer should be able to follow these steps from a fresh clone and reach a successful `/api/v1/health` response in under 15 minutes.

---

## Prerequisites

| Tool | Version | Purpose |
|---|---|---|
| Git | any recent | clone the repository |
| .NET SDK | **9.0** or newer | build, test, and run the backend |
| Node.js | **22 LTS** (or newer LTS) | install frontend dependencies and run Vite |
| SQL Server | **2019+** (LocalDB acceptable for dev) | persistence layer |
| `dotnet-ef` global tool | matches SDK | apply migrations |

Install the EF Core tool once:

```text
dotnet tool install --global dotnet-ef
```

A SQL Server connection string is required. Acceptable forms:

- **Windows + LocalDB**: `Server=(localdb)\\MSSQLLocalDB;Database=TrackFlow;Trusted_Connection=True;MultipleActiveResultSets=true`
- **Docker container**: `Server=localhost,1433;Database=TrackFlow;User Id=sa;Password=...;TrustServerCertificate=True`
- **Remote**: any standard SQL Server connection string.

---

## First-time setup (one-time per clone)

```text
git clone <repo-url>
cd TrackFlow
dotnet restore
```

Set secrets for the API project (never commit them):

```text
cd src/TrackFlow.API
dotnet user-secrets set "ConnectionStrings:Default" "<your sql server connection string>"
dotnet user-secrets set "Jwt:SigningKey" "<a 32+ character random secret>"
dotnet user-secrets set "Jwt:Issuer" "trackflow-api"
dotnet user-secrets set "Jwt:Audience" "trackflow-clients"
dotnet user-secrets set "Cors:AllowedOrigins:0" "http://localhost:5173"
cd ../..
```

Apply the initial Identity migration:

```text
dotnet ef database update --project src/TrackFlow.Infrastructure --startup-project src/TrackFlow.API
```

> The API will NOT auto-apply migrations at startup (spec clarification Q1; FR-008). Running migrations is always an explicit command.

Install frontend dependencies:

```text
cd frontend
npm install
cd ..
```

---

## Run the backend

```text
dotnet run --project src/TrackFlow.API
```

The API binds to `https://localhost:7271` (or as configured in `launchSettings.json`).

Verify health:

```text
curl https://localhost:7271/api/v1/health
```

Expected response (status 200):

```json
{
  "status": "healthy",
  "timestamp": "2026-05-13T14:23:01Z",
  "database": { "connected": true, "latencyMs": 12 }
}
```

---

## Run the frontend

```text
cd frontend
npm run dev
```

Open the printed URL (typically `http://localhost:5173`). The placeholder page renders:

- Page background uses the `slate` token from `product-plan/design-system/`.
- Heading text uses **Space Grotesk**.
- Body text uses **Inter**.
- A small monospaced numeric sample uses **JetBrains Mono**.
- A `violet` accent is visible.

---

## End-to-end auth smoke test

Register a user (capture the `accessToken` from the response):

```text
curl -X POST https://localhost:7271/api/v1/auth/register \
  -H "Content-Type: application/json" \
  -d '{"email":"alice@example.com","password":"swift-river-7"}'
```

Call the protected endpoint with the returned token:

```text
curl https://localhost:7271/api/v1/whoami \
  -H "Authorization: Bearer <paste accessToken here>"
```

Expected response (status 200):

```json
{ "userId": "9b3a1f2c-...", "email": "alice@example.com" }
```

---

## Run the test suites

From the repo root:

```text
dotnet test
```

All three test projects build and execute:

- `TrackFlow.Domain.Tests` — pure unit tests (zero mocks).
- `TrackFlow.Application.Tests` — unit tests with mocked interfaces (Moq).
- `TrackFlow.API.Tests` — integration tests booting `WebApplicationFactory<Program>` against a real SQL Server (uses `TRACKFLOW_TEST_CONNECTION` env var if set; falls back to a `_test`-suffixed LocalDB).

The architecture-rule tests (in `TrackFlow.API.Tests/Architecture/DependencyRuleTests.cs`) fail the build if any inward-dependency rule is violated (FR-022, SC-005).

---

## Troubleshooting

| Symptom | Cause | Fix |
|---|---|---|
| API throws `OptionsValidationException` on startup citing `Jwt:SigningKey` | JWT secret missing from user-secrets/appsettings | Re-run the `dotnet user-secrets set` commands above. |
| API throws on CORS allow-list being empty | `Cors:AllowedOrigins` not set | Set at least one origin via user-secrets (e.g., `http://localhost:5173`). |
| SQL Server unreachable during boot | DB stopped or wrong connection string | Verify the connection string; the API still starts and `/api/v1/health` will report `unhealthy`. |
| Calling an endpoint returns 404 | Missing `/api/v1` prefix | All endpoints live under `/api/v1/...` (FR-027). |
| Inward-dependency violation goes undetected | Reference added directly to `.csproj` without running tests | Run `dotnet test` — `DependencyRuleTests` fails the build. |
| Migration command says no migrations exist | Wrong `--project` argument | Use `--project src/TrackFlow.Infrastructure --startup-project src/TrackFlow.API`. |

---

## Demo script (Definition of Done for `/speckit-implement`)

A working demo of the Foundation spec consists of, in order:

1. `dotnet test` — all three test projects pass, including `DependencyRuleTests`.
2. `dotnet run --project src/TrackFlow.API` — API starts cleanly.
3. `curl /api/v1/health` — 200 with `database.connected: true`.
4. `register` → `/whoami` cycle — 201 then 200, returning the same `userId`.
5. `cd frontend && npm run dev` — placeholder page renders with the three Design OS fonts and the violet accent.
6. Add a deliberate `<ProjectReference>` from `TrackFlow.Domain` to `TrackFlow.Infrastructure` — `dotnet test` fails on `DependencyRuleTests` with a clear message. Revert.

When all six steps succeed in one session, Foundation is done.
