---
description: "Task list for Spec 000 — Foundation"
---

# Tasks: Spec 000 — Foundation

**Input**: Design documents from `specs/001-foundation/`
**Prerequisites**: plan.md ✅ · spec.md ✅ · research.md ✅ · data-model.md ✅ · contracts/ ✅ · quickstart.md ✅

**Tests**: REQUIRED. Constitution Principle VI mandates layer-specific tests (Domain unit, Application mocked unit, API integration with real DB). Skipping the test phase is not permitted.

**Organization**: Tasks are grouped by user story so each story can be implemented and demonstrated independently. The four user stories map to:

- US1 — Backend builds and `/api/v1/health` works (P1, MVP)
- US2 — Register / login / whoami JWT flow (P2)
- US3 — Layer-specific tests run (P3)
- US4 — Frontend scaffold renders with Design OS tokens (P3)

**Author guidance for a small-model implementer**: every task below is a single atomic commit (`[T###] short description`). Each task lists its exact file path and the precise content/contract it must produce. Where a task creates a class, the **public surface** (members, types, attributes) is named explicitly. Do not invent additional members. If you must deviate, stop and ask. NuGet package versions are pinned. After every task, run the verification command in the task description before committing.

---

## Path Conventions (this feature)

- **Backend root**: `src/` and `tests/` at repo root
- **Backend production projects**:
  - `src/TrackFlow.Domain/`
  - `src/TrackFlow.Application/`
  - `src/TrackFlow.Infrastructure/`
  - `src/TrackFlow.API/`
- **Backend test projects**:
  - `tests/TrackFlow.Domain.Tests/`
  - `tests/TrackFlow.Application.Tests/`
  - `tests/TrackFlow.API.Tests/`
- **Frontend**: `frontend/` at repo root (Vite + React 18 + TS + Tailwind v4)
- **Design OS export**: `product-plan/` (READ-ONLY — never edit)

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Repo-level files that every project depends on. No code yet.

- [x] T001 Create the directory skeleton at repo root: `src/`, `tests/`, `frontend/`. Verify with `ls` that each exists and is empty (other than `frontend/` which will be populated later).

- [x] T002 [P] Create `.gitignore` at repo root covering both .NET and Node.js artifacts. Include at minimum: `bin/`, `obj/`, `*.user`, `node_modules/`, `dist/`, `.vs/`, `.vscode/*` (but keep `.vscode/settings.json` if present), `*.log`, `appsettings.*.local.json`, and the user-secrets-related `secrets.json` (defensive). Verify by checking the file exists and contains `node_modules/`.

- [x] T003 [P] Create `Directory.Build.props` at repo root with:
  - `<TargetFramework>net9.0</TargetFramework>`
  - `<Nullable>enable</Nullable>`
  - `<ImplicitUsings>enable</ImplicitUsings>`
  - `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` inside a `<PropertyGroup Condition="'$(IsTestProject)' != 'true'">` block (test projects keep warnings as warnings)
  - `<EnableNETAnalyzers>true</EnableNETAnalyzers>` and `<AnalysisMode>AllEnabledByDefault</AnalysisMode>`
    Verify by running `dotnet build` (will succeed once projects exist; for now just confirm the file is at the repo root).

- [x] T004 [P] Create `.editorconfig` at repo root. Required entries:
  - `root = true`
  - Default: 4-space indent for `*.cs`, 2-space for `*.{json,yml,yaml,ts,tsx,js,jsx,css}`
  - `dotnet_diagnostic.CA1062.severity = error` (validate non-null arguments)
  - `dotnet_diagnostic.CA1305.severity = error` (specify IFormatProvider)
  - `dotnet_diagnostic.CA2007.severity = error` (ConfigureAwait)
  - `dotnet_diagnostic.IDE0005.severity = warning` (unused usings)
  - For `tests/**/*.cs`: override `dotnet_diagnostic.CA1062.severity = none` (test args are deterministic)
    Verify by reading the file back and confirming each rule line is present.

- [x] T005 [P] Create `TrackFlow.sln` at repo root by running `dotnet new sln -n TrackFlow`. Verify the file `TrackFlow.sln` exists at the repo root.

**Checkpoint**: Repo-level files in place. No projects yet.

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Build the four production projects and three test projects, register all DI, and produce the initial migration. Every user story below this point depends on this phase.

> **⚠️ CRITICAL**: User story phases (Phase 3+) MUST NOT begin until this phase is complete and `dotnet build` succeeds at the repo root.

### 2.1 Domain project

- [x] T006 Create the Domain project: `dotnet new classlib -n TrackFlow.Domain -o src/TrackFlow.Domain -f net9.0`. Then `dotnet sln add src/TrackFlow.Domain/TrackFlow.Domain.csproj`. Delete the auto-generated `Class1.cs`. The Domain `.csproj` MUST have **no `PackageReference`** entries — Domain depends only on the BCL (Constitution I).

- [x] T007 [P] [US-ALL] Create `src/TrackFlow.Domain/Common/IClock.cs`:

  ```csharp
  namespace TrackFlow.Domain.Common;
  public interface IClock { DateTimeOffset UtcNow { get; } }
  ```

  Verify `dotnet build src/TrackFlow.Domain` succeeds.

- [x] T008 [P] [US-ALL] Create `src/TrackFlow.Domain/ValueObjects/Timestamps.cs`. Public surface:
  - `public sealed record Timestamps`
  - Properties: `DateTimeOffset CreatedAt { get; }`, `DateTimeOffset UpdatedAt { get; private set; }`, `bool IsDeleted { get; private set; }`
  - Private constructor enforcing: both timestamps `Offset == TimeSpan.Zero`, `UpdatedAt >= CreatedAt`. Throw `ArgumentException` otherwise.
  - Static factory: `public static Timestamps New(IClock clock)` → returns instance with both timestamps = `clock.UtcNow`, `IsDeleted = false`. Throws `ArgumentNullException` if clock is null.
  - Method: `public Timestamps Touch(IClock clock)` → returns a NEW record (records are immutable; mutate via `with`) with `UpdatedAt = clock.UtcNow`, `IsDeleted` unchanged. Throws `InvalidOperationException` if already deleted.
  - Method: `public Timestamps MarkDeleted(IClock clock)` → returns new record with `UpdatedAt = clock.UtcNow`, `IsDeleted = true`. Throws `InvalidOperationException` if already deleted.
    Verify `dotnet build src/TrackFlow.Domain` succeeds.

### 2.2 Application project

- [x] T009 Create the Application project: `dotnet new classlib -n TrackFlow.Application -o src/TrackFlow.Application -f net9.0`. Add it to the solution. Delete `Class1.cs`. Add a project reference to Domain: `dotnet add src/TrackFlow.Application reference src/TrackFlow.Domain`. Add NuGet packages (use versions compatible with .NET 9):
  - `FluentValidation` (11.x)
  - `FluentValidation.DependencyInjectionExtensions` (11.x)
  - `Microsoft.Extensions.DependencyInjection.Abstractions` (9.x)
  - `Microsoft.Extensions.Options` (9.x)

- [x] T010 [P] [US2] Create `src/TrackFlow.Application/Auth/Dtos/RegisterRequest.cs`:

  ```csharp
  namespace TrackFlow.Application.Auth.Dtos;
  public sealed record RegisterRequest(string Email, string Password);
  ```

- [x] T011 [P] [US2] Create `src/TrackFlow.Application/Auth/Dtos/LoginRequest.cs`:

  ```csharp
  namespace TrackFlow.Application.Auth.Dtos;
  public sealed record LoginRequest(string Email, string Password);
  ```

- [x] T012 [P] [US2] Create `src/TrackFlow.Application/Auth/Dtos/AuthResponse.cs`:

  ```csharp
  namespace TrackFlow.Application.Auth.Dtos;
  public sealed record AuthResponse(
      string AccessToken,
      string TokenType,
      DateTimeOffset ExpiresAt,
      Guid UserId,
      string Email);
  ```

  Note: `TokenType` is always `"Bearer"`. The default JSON serializer will emit camelCase keys (`accessToken`, `tokenType`, `expiresAt`, `userId`, `email`) per Constitution V.

- [x] T013 [P] [US2] Create `src/TrackFlow.Application/Auth/Dtos/WhoAmIResponse.cs`:

  ```csharp
  namespace TrackFlow.Application.Auth.Dtos;
  public sealed record WhoAmIResponse(Guid UserId, string Email);
  ```

- [x] T014 [P] [US1] Create `src/TrackFlow.Application/Health/Dtos/HealthResponse.cs`:

  ```csharp
  namespace TrackFlow.Application.Health.Dtos;
  public sealed record HealthResponse(
      string Status,
      DateTimeOffset Timestamp,
      DatabaseHealth Database);

  public sealed record DatabaseHealth(bool Connected, int LatencyMs);
  ```

- [x] T015 [P] [US2] Create `src/TrackFlow.Application/Auth/Validators/RegisterRequestValidator.cs`:

  ```csharp
  using FluentValidation;
  using TrackFlow.Application.Auth.Dtos;

  namespace TrackFlow.Application.Auth.Validators;

  public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
  {
      public RegisterRequestValidator()
      {
          RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
          RuleFor(x => x.Password)
              .NotEmpty()
              .MinimumLength(10)
              .Matches(@"\d").WithMessage("Password must contain at least one digit.")
              .Matches(@"[a-z]").WithMessage("Password must contain at least one lowercase letter.");
      }
  }
  ```

- [x] T016 [P] [US2] Create `src/TrackFlow.Application/Auth/Validators/LoginRequestValidator.cs` with rules: `Email` NotEmpty + EmailAddress; `Password` NotEmpty.

- [x] T017 [P] [US2] Create `src/TrackFlow.Application/Auth/Services/IIdentityService.cs`:

  ```csharp
  namespace TrackFlow.Application.Auth.Services;
  public interface IIdentityService
  {
      Task<IdentityOperationResult> CreateUserAsync(string email, string password, CancellationToken ct);
      Task<IdentityOperationResult> ValidateCredentialsAsync(string email, string password, CancellationToken ct);
      Task<(Guid UserId, string Email)?> GetUserByEmailAsync(string email, CancellationToken ct);
  }

  public sealed record IdentityOperationResult(bool Succeeded, Guid? UserId, string? Email, IReadOnlyList<string> Errors)
  {
      public static IdentityOperationResult Success(Guid userId, string email)
          => new(true, userId, email, Array.Empty<string>());
      public static IdentityOperationResult Failure(params string[] errors)
          => new(false, null, null, errors);
  }
  ```

- [x] T018 [P] [US2] Create `src/TrackFlow.Application/Auth/Services/IJwtTokenGenerator.cs`:

  ```csharp
  namespace TrackFlow.Application.Auth.Services;
  public interface IJwtTokenGenerator
  {
      (string AccessToken, DateTimeOffset ExpiresAt) Generate(Guid userId, string email);
  }
  ```

- [x] T019 [P] [US1] Create `src/TrackFlow.Application/Health/Services/IDatabaseHealthChecker.cs`:

  ```csharp
  namespace TrackFlow.Application.Health.Services;
  public interface IDatabaseHealthChecker
  {
      Task<(bool Connected, int LatencyMs)> CheckAsync(CancellationToken ct);
  }
  ```

- [x] T020 [US2] Create `src/TrackFlow.Application/Auth/Services/IAuthService.cs`:

  ```csharp
  using TrackFlow.Application.Auth.Dtos;
  namespace TrackFlow.Application.Auth.Services;
  public interface IAuthService
  {
      Task<AuthOutcome> RegisterAsync(RegisterRequest request, CancellationToken ct);
      Task<AuthOutcome> LoginAsync(LoginRequest request, CancellationToken ct);
  }
  public sealed record AuthOutcome(bool Succeeded, AuthResponse? Response, IReadOnlyList<string> Errors);
  ```

- [x] T021 [US2] Create `src/TrackFlow.Application/Auth/Services/AuthService.cs`. Constructor injects `IIdentityService`, `IJwtTokenGenerator`, `IValidator<RegisterRequest>`, `IValidator<LoginRequest>`, `IClock`. No `new` keyword on dependencies.
  - `RegisterAsync`: validate → call `IIdentityService.CreateUserAsync` → on success, call `IJwtTokenGenerator.Generate` → return `AuthOutcome` with `AuthResponse`. On failure, return `AuthOutcome(false, null, errors)`.
  - `LoginAsync`: validate → call `IIdentityService.ValidateCredentialsAsync` → on success, call `IJwtTokenGenerator.Generate` → return `AuthOutcome`. On failure, return `AuthOutcome(false, null, ["Invalid credentials"])` (do NOT distinguish "user not found" from "wrong password" — US2 AC3).

- [x] T022 [US-ALL] Create `src/TrackFlow.Application/Extensions/ApplicationServiceCollectionExtensions.cs`:

  ```csharp
  using FluentValidation;
  using Microsoft.Extensions.DependencyInjection;
  using TrackFlow.Application.Auth.Services;
  using TrackFlow.Application.Auth.Validators;

  namespace TrackFlow.Application.Extensions;

  public static class ApplicationServiceCollectionExtensions
  {
      public static IServiceCollection AddApplicationServices(this IServiceCollection services)
      {
          services.AddScoped<IAuthService, AuthService>();
          services.AddValidatorsFromAssemblyContaining<RegisterRequestValidator>();
          return services;
      }
  }
  ```

  Verify `dotnet build src/TrackFlow.Application` succeeds.

### 2.3 Infrastructure project

- [x] T023 Create the Infrastructure project: `dotnet new classlib -n TrackFlow.Infrastructure -o src/TrackFlow.Infrastructure -f net9.0`. Add to solution. Delete `Class1.cs`. Add references: `dotnet add src/TrackFlow.Infrastructure reference src/TrackFlow.Application src/TrackFlow.Domain`. Add NuGet packages (versions compatible with .NET 9):
  - `Microsoft.EntityFrameworkCore.SqlServer` (9.x)
  - `Microsoft.EntityFrameworkCore.Design` (9.x) — for migrations
  - `Microsoft.AspNetCore.Identity.EntityFrameworkCore` (9.x)
  - `Microsoft.AspNetCore.Authentication.JwtBearer` (9.x)
  - `System.IdentityModel.Tokens.Jwt` (8.x)
  - `Microsoft.Extensions.Options.ConfigurationExtensions` (9.x)
  - `Microsoft.Extensions.Options.DataAnnotations` (9.x)

- [x] T024 [P] [US-ALL] Create `src/TrackFlow.Infrastructure/Persistence/ApplicationUser.cs`:

  ```csharp
  using Microsoft.AspNetCore.Identity;
  namespace TrackFlow.Infrastructure.Persistence;
  public sealed class ApplicationUser : IdentityUser<Guid>
  {
      public DateTimeOffset CreatedAt { get; set; }
      public DateTimeOffset UpdatedAt { get; set; }
      public bool IsDeleted { get; set; }
  }
  ```

- [x] T025 [US-ALL] Create `src/TrackFlow.Infrastructure/Persistence/TrackFlowDbContext.cs`. Inherit from `IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>`. In `OnModelCreating`:
  - Call `base.OnModelCreating(builder)`.
  - For `ApplicationUser`: configure `CreatedAt` and `UpdatedAt` as required; configure global query filter `e => !e.IsDeleted`.
    Constructor accepts `DbContextOptions<TrackFlowDbContext>`.

- [x] T026 [P] [US2] Create `src/TrackFlow.Infrastructure/Auth/JwtOptions.cs`:

  ```csharp
  using System.ComponentModel.DataAnnotations;
  namespace TrackFlow.Infrastructure.Auth;
  public sealed class JwtOptions
  {
      public const string SectionName = "Jwt";
      [Required, MinLength(32)] public string SigningKey { get; set; } = string.Empty;
      [Required] public string Issuer { get; set; } = string.Empty;
      [Required] public string Audience { get; set; } = string.Empty;
      [Range(1, 24)] public int AccessTokenLifetimeHours { get; set; } = 8;
  }
  ```

- [x] T027 [P] [US-ALL] Create `src/TrackFlow.Infrastructure/Cors/CorsOptions.cs`:

  ```csharp
  using System.ComponentModel.DataAnnotations;
  namespace TrackFlow.Infrastructure.Cors;
  public sealed class CorsOptions
  {
      public const string SectionName = "Cors";
      [Required, MinLength(1)] public string[] AllowedOrigins { get; set; } = Array.Empty<string>();
  }
  ```

- [x] T028 [P] [US-ALL] Create `src/TrackFlow.Infrastructure/Time/SystemClock.cs`:

  ```csharp
  using TrackFlow.Domain.Common;
  namespace TrackFlow.Infrastructure.Time;
  public sealed class SystemClock : IClock
  {
      public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
  }
  ```

- [x] T029 [US2] Create `src/TrackFlow.Infrastructure/Auth/JwtTokenGenerator.cs`. Class implements `IJwtTokenGenerator`. Constructor injects `IOptions<JwtOptions>` and `IClock`. `Generate(userId, email)`:
  1. Build claims: `Sub` = userId.ToString(), `Email` = email, `Jti` = Guid.NewGuid().ToString().
  2. Compute `expiresAt = clock.UtcNow + TimeSpan.FromHours(options.AccessTokenLifetimeHours)`.
  3. Sign with `SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SigningKey))` using `HmacSha256`.
  4. Return `(token, expiresAt)` via `JwtSecurityTokenHandler.WriteToken`.

- [x] T030 [US2] Create `src/TrackFlow.Infrastructure/Auth/IdentityService.cs`. Class implements `IIdentityService`. Constructor injects `UserManager<ApplicationUser>` and `IClock`.
  - `CreateUserAsync`: build `new ApplicationUser { Id = Guid.NewGuid(), UserName = email, Email = email, CreatedAt = clock.UtcNow, UpdatedAt = clock.UtcNow, IsDeleted = false }`. Call `userManager.CreateAsync(user, password)`. Return `IdentityOperationResult.Success(user.Id, user.Email)` or `Failure(result.Errors.Select(e => e.Description).ToArray())`.
  - `ValidateCredentialsAsync`: `var user = await userManager.FindByEmailAsync(email); if (user is null || user.IsDeleted) return Failure("Invalid credentials"); var ok = await userManager.CheckPasswordAsync(user, password); return ok ? Success(user.Id, user.Email!) : Failure("Invalid credentials");`
  - `GetUserByEmailAsync`: returns `(user.Id, user.Email!)` if found and not deleted, else null.

- [x] T031 [P] [US1] Create `src/TrackFlow.Infrastructure/Health/DatabaseHealthChecker.cs`. Class implements `IDatabaseHealthChecker`. Constructor injects `TrackFlowDbContext`. `CheckAsync` measures `Stopwatch` around `await DbContext.Database.CanConnectAsync(ct)`; returns `(connected, (int)stopwatch.ElapsedMilliseconds)`. On exception, return `(false, (int)stopwatch.ElapsedMilliseconds)`.

- [x] T032 [US-ALL] Create `src/TrackFlow.Infrastructure/Extensions/InfrastructureServiceCollectionExtensions.cs`. Public method:

  ```csharp
  public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
  ```

  Body must register, in order:
  1. `services.AddOptions<JwtOptions>().Bind(configuration.GetSection(JwtOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();`
  2. `services.AddOptions<CorsOptions>().Bind(configuration.GetSection(CorsOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();`
  3. `services.AddDbContext<TrackFlowDbContext>(o => o.UseSqlServer(configuration.GetConnectionString("Default") ?? throw new InvalidOperationException("ConnectionStrings:Default is missing.")));`
  4. `services.AddIdentity<ApplicationUser, IdentityRole<Guid>>(opt => { opt.Password.RequiredLength = 10; opt.Password.RequireDigit = true; opt.Password.RequireLowercase = true; opt.Password.RequireUppercase = false; opt.Password.RequireNonAlphanumeric = false; opt.User.RequireUniqueEmail = true; }).AddEntityFrameworkStores<TrackFlowDbContext>().AddDefaultTokenProviders();`
  5. JWT bearer:
     ```csharp
     var jwt = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
         ?? throw new InvalidOperationException("Jwt section missing.");
     services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
     {
         o.TokenValidationParameters = new TokenValidationParameters
         {
             ValidateIssuer = true, ValidIssuer = jwt.Issuer,
             ValidateAudience = true, ValidAudience = jwt.Audience,
             ValidateLifetime = true,
             IssuerSigningKey = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(jwt.SigningKey)),
             ValidateIssuerSigningKey = true
         };
     });
     services.AddAuthorization();
     ```
  6. `services.AddSingleton<IClock, SystemClock>();`
  7. `services.AddScoped<IIdentityService, IdentityService>();`
  8. `services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();`
  9. `services.AddScoped<IDatabaseHealthChecker, DatabaseHealthChecker>();`
     Return `services`.

- [x] T033 [US-ALL] Generate the initial migration. From repo root:
  ```text
  dotnet ef migrations add InitialIdentitySchema \
      --project src/TrackFlow.Infrastructure \
      --startup-project src/TrackFlow.API \
      --output-dir Persistence/Migrations
  ```
  This requires T034 (API project) to exist first — if `dotnet ef` fails with "no startup project", do T034–T037 first and come back. Verify a folder `src/TrackFlow.Infrastructure/Persistence/Migrations/` exists with a `*_InitialIdentitySchema.cs` file.

### 2.4 API project

- [x] T034 Create the API project: `dotnet new webapi -n TrackFlow.API -o src/TrackFlow.API -f net9.0 --use-controllers --no-openapi`. Add to solution. Add references: `dotnet add src/TrackFlow.API reference src/TrackFlow.Infrastructure src/TrackFlow.Application src/TrackFlow.Domain`. Add NuGet packages: `Serilog.AspNetCore` (8.x), `Serilog.Sinks.Console` (6.x), `Swashbuckle.AspNetCore` (6.x).

- [x] T035 [P] [US-ALL] Replace `src/TrackFlow.API/appsettings.json` with:

  ```json
  {
    "Serilog": {
      "MinimumLevel": {
        "Default": "Information",
        "Override": {
          "Microsoft": "Warning",
          "Microsoft.Hosting.Lifetime": "Information"
        }
      },
      "WriteTo": [{ "Name": "Console" }]
    },
    "Jwt": {
      "SigningKey": "",
      "Issuer": "trackflow-api",
      "Audience": "trackflow-clients",
      "AccessTokenLifetimeHours": 8
    },
    "Cors": { "AllowedOrigins": [] },
    "ConnectionStrings": { "Default": "" },
    "AllowedHosts": "*"
  }
  ```

  Note: `SigningKey`, `ConnectionStrings:Default`, and `Cors:AllowedOrigins` are filled in via user-secrets at runtime per `quickstart.md`. An empty value triggers `ValidateOnStart()` failure — that is intentional.

- [x] T036 [P] [US-ALL] Create `src/TrackFlow.API/appsettings.Development.json`:

  ```json
  {
    "Serilog": { "MinimumLevel": { "Default": "Debug" } }
  }
  ```

- [x] T037 [US-ALL] Create `src/TrackFlow.API/Extensions/PresentationServiceCollectionExtensions.cs`. Public method:

  ```csharp
  public static IServiceCollection AddPresentationServices(this IServiceCollection services, IConfiguration configuration)
  ```

  Body:
  1. `services.AddControllers();`
  2. `services.AddEndpointsApiExplorer();`
  3. `services.AddSwaggerGen();`
  4. `services.AddCors(opt => opt.AddPolicy("TrackFlowDefault", b => { var origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>(); b.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod().AllowCredentials(); }));`
     Return `services`. The CORS policy name `"TrackFlowDefault"` is referenced by Program.cs.

- [x] T038 [US-ALL] Replace `src/TrackFlow.API/Program.cs` with the composition root. Exact body:

  ```csharp
  using Serilog;
  using TrackFlow.API.Extensions;
  using TrackFlow.Application.Extensions;
  using TrackFlow.Infrastructure.Extensions;

  Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateBootstrapLogger();

  try
  {
      var builder = WebApplication.CreateBuilder(args);
      builder.Host.UseSerilog((ctx, sp, cfg) => cfg.ReadFrom.Configuration(ctx.Configuration));

      builder.Services.AddApplicationServices();
      builder.Services.AddInfrastructureServices(builder.Configuration);
      builder.Services.AddPresentationServices(builder.Configuration);

      var app = builder.Build();
      app.UseSerilogRequestLogging();
      if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }
      app.UseCors("TrackFlowDefault");
      app.UseAuthentication();
      app.UseAuthorization();
      app.MapControllers();
      app.Run();
  }
  catch (Exception ex)
  {
      Log.Fatal(ex, "TrackFlow API terminated unexpectedly");
      throw;
  }
  finally { Log.CloseAndFlush(); }

  public partial class Program { }
  ```

  The `public partial class Program { }` line is REQUIRED so `WebApplicationFactory<Program>` (in API tests) can find the entry-point class.

**Checkpoint**: Foundation ready. Run `dotnet build` at repo root — all four production projects MUST build with zero warnings. Test projects come in Phase 5 (US3).

---

## Phase 3: User Story 1 — `/api/v1/health` works (Priority: P1) 🎯 MVP

**Goal**: A `GET /api/v1/health` returns 200 with DB connectivity status when the API is running.

**Independent Test**: Run `dotnet run --project src/TrackFlow.API`. Then `curl https://localhost:7271/api/v1/health` (or whichever port `launchSettings.json` assigns). Expect HTTP 200 with `status: "healthy"` and `database.connected: true` when SQL Server is reachable.

- [x] T039 [US1] Create `src/TrackFlow.API/Controllers/HealthController.cs`. Class is `[ApiController] [Route("api/v1/health")]`, inherits `ControllerBase`. Constructor injects `IDatabaseHealthChecker` and `IClock`. Single action:
  ```csharp
  [HttpGet]
  public async Task<IActionResult> Get(CancellationToken ct)
  {
      var (connected, latencyMs) = await _checker.CheckAsync(ct);
      var response = new HealthResponse(
          connected ? "healthy" : "unhealthy",
          _clock.UtcNow,
          new DatabaseHealth(connected, latencyMs));
      return connected ? Ok(response) : StatusCode(503, response);
  }
  ```
  Verify by starting the API and running `curl <base>/api/v1/health`.

**Checkpoint US1**: At this point a developer can clone, apply migrations, run the API, and see `/api/v1/health` return 200. US1 (P1, MVP) is demonstrable. STOP and validate here if doing incremental delivery.

---

## Phase 4: User Story 2 — Register / Login / WhoAmI (Priority: P2)

**Goal**: A developer can register, receive a JWT, and call `GET /api/v1/whoami` with that JWT successfully.

**Independent Test**: With the API running, `POST /api/v1/auth/register` with valid email + password → 201 with `accessToken`. Then `GET /api/v1/whoami` with `Authorization: Bearer <token>` → 200 with `{ userId, email }`. With an invalid token → 401.

- [x] T040 [US2] Create `src/TrackFlow.API/Controllers/AuthController.cs`. Class is `[ApiController] [Route("api/v1/auth")]`, inherits `ControllerBase`. Constructor injects `IAuthService`. Two actions:

  ```csharp
  [HttpPost("register")]
  public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken ct)
  {
      var outcome = await _auth.RegisterAsync(request, ct);
      if (!outcome.Succeeded)
          return ValidationProblem(new ValidationProblemDetails(
              new Dictionary<string, string[]> { ["registration"] = outcome.Errors.ToArray() }));
      return StatusCode(201, outcome.Response);
  }

  [HttpPost("login")]
  public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
  {
      var outcome = await _auth.LoginAsync(request, ct);
      if (!outcome.Succeeded)
          return Unauthorized();   // do NOT echo the error list — US2 AC3 no information leak
      return Ok(outcome.Response);
  }
  ```

- [x] T041 [US2] Create `src/TrackFlow.API/Controllers/WhoAmIController.cs`. Class is `[ApiController] [Route("api/v1/whoami")] [Authorize]`, inherits `ControllerBase`. Single action:

  ```csharp
  [HttpGet]
  public IActionResult Get()
  {
      var sub = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                ?? User.FindFirst("sub")?.Value;
      var email = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value
                  ?? User.FindFirst("email")?.Value;
      if (sub is null || email is null || !Guid.TryParse(sub, out var userId))
          return Unauthorized();
      return Ok(new WhoAmIResponse(userId, email));
  }
  ```

- [x] T042 [US2] Verify end-to-end auth flow via the curl steps in `specs/001-foundation/quickstart.md` (the "End-to-end auth smoke test" section). Both calls must succeed.

**Checkpoint US2**: At this point a developer can register, obtain a JWT, and reach a protected endpoint. US2 is demonstrable.

---

## Phase 5: User Story 3 — Layer-specific tests run (Priority: P3)

**Goal**: A developer can run `dotnet test` and see all three test projects build and execute, including a real-DB integration smoke test and an architecture-rule test.

**Independent Test**: From the repo root, `dotnet test`. All three test projects must pass at least one test each. `DependencyRuleTests` must fail the build if an inward-dependency rule is broken.

- [x] T043 [US3] Create the Domain test project: `dotnet new xunit -n TrackFlow.Domain.Tests -o tests/TrackFlow.Domain.Tests -f net9.0`. Add to solution. Add reference: `dotnet add tests/TrackFlow.Domain.Tests reference src/TrackFlow.Domain`. Add NuGet: `FluentAssertions` (6.x or 7.x). Delete the auto-generated test file.

- [x] T044 [P] [US3] Create `tests/TrackFlow.Domain.Tests/ValueObjects/TimestampsTests.cs`. xUnit test class. Include at minimum these tests:
  - `New_WithFakeClock_SetsBothTimestampsToClockUtcNow()` — uses an in-test `FakeClock` (anonymous class implementing `IClock`) to assert the deterministic timestamp.
  - `New_WithNullClock_Throws()` — asserts `ArgumentNullException`.
  - `Touch_WhenDeleted_Throws()` — call `MarkDeleted` then `Touch` → `InvalidOperationException`.
  - `MarkDeleted_SetsIsDeletedTrueAndUpdatesUpdatedAt()`.
    Use FluentAssertions (`result.Should().Be(...)`).
    Verify `dotnet test tests/TrackFlow.Domain.Tests` passes.

- [x] T045 [US3] Create the Application test project: `dotnet new xunit -n TrackFlow.Application.Tests -o tests/TrackFlow.Application.Tests -f net9.0`. Add to solution. Add references: `dotnet add tests/TrackFlow.Application.Tests reference src/TrackFlow.Application src/TrackFlow.Domain`. Add NuGet: `Moq` (4.x), `FluentAssertions` (6.x or 7.x). Delete auto-generated test file.

- [x] T046 [P] [US3] Create `tests/TrackFlow.Application.Tests/Auth/AuthServiceTests.cs`. xUnit class. Include at minimum:
  - `RegisterAsync_WithValidRequest_ReturnsAuthResponse()` — mock `IIdentityService.CreateUserAsync` to return `Success(userId, email)`; mock `IJwtTokenGenerator.Generate` to return a fixed token; mock validators to return `ValidationResult` with no errors; assert the outcome contains the expected AuthResponse.
  - `RegisterAsync_WithInvalidEmail_ReturnsFailureWithoutCallingIdentity()` — make the validator return an error; assert `IIdentityService.CreateUserAsync` is never called (Moq `Verify(..., Times.Never)`).
  - `LoginAsync_WhenIdentityFails_ReturnsGenericErrorWithoutLeak()` — mock `ValidateCredentialsAsync` to return Failure; assert the outcome's Errors contains exactly `"Invalid credentials"` (no specific detail leak).
    Verify `dotnet test tests/TrackFlow.Application.Tests` passes.

- [x] T047 [US3] Create the API test project: `dotnet new xunit -n TrackFlow.API.Tests -o tests/TrackFlow.API.Tests -f net9.0`. Add to solution. Add references: `dotnet add tests/TrackFlow.API.Tests reference src/TrackFlow.API src/TrackFlow.Infrastructure src/TrackFlow.Application src/TrackFlow.Domain`. Add NuGet: `Microsoft.AspNetCore.Mvc.Testing` (9.x), `FluentAssertions` (6.x or 7.x), `NetArchTest.Rules` (1.x). Delete auto-generated test file.

- [x] T048 [US3] Create `tests/TrackFlow.API.Tests/TrackFlowApiFactory.cs`. Class inherits `WebApplicationFactory<Program>`, implements `IAsyncLifetime`.
  - Override `ConfigureWebHost` to replace the `TrackFlowDbContext` registration with one whose connection string comes from environment variable `TRACKFLOW_TEST_CONNECTION` (fallback `Server=(localdb)\\MSSQLLocalDB;Database=TrackFlow_test;Trusted_Connection=True;MultipleActiveResultSets=true`).
  - Also override the configuration to provide a valid `Jwt:SigningKey` (e.g., a 64-char fixed string), `Jwt:Issuer = "test"`, `Jwt:Audience = "test"`, `Cors:AllowedOrigins = ["http://localhost:5173"]` so `ValidateOnStart` passes.
  - `InitializeAsync`: get the `TrackFlowDbContext` from a scoped service provider; call `await db.Database.MigrateAsync()` (tests are allowed to migrate automatically — only the runtime API is forbidden from doing so).
  - `DisposeAsync`: call `await db.Database.EnsureDeletedAsync()` to drop the test database.

- [x] T049 [P] [US3] Create `tests/TrackFlow.API.Tests/Health/HealthEndpointTests.cs`. xUnit class implements `IClassFixture<TrackFlowApiFactory>`. Test `Get_Health_ReturnsHealthy_WhenDatabaseIsReachable`:
  - Use `factory.CreateClient()` to GET `/api/v1/health`.
  - Assert status 200.
  - Assert body deserializes to `HealthResponse` with `Status == "healthy"` and `Database.Connected == true`.

- [x] T050 [P] [US3] Create `tests/TrackFlow.API.Tests/Architecture/DependencyRuleTests.cs`. xUnit class. Tests using `NetArchTest.Rules`:
  - `Domain_MustNotDependOn_OtherTrackFlowAssemblies` — `Types.InAssembly(typeof(TrackFlow.Domain.Common.IClock).Assembly).Should().NotHaveDependencyOnAny("TrackFlow.Application", "TrackFlow.Infrastructure", "TrackFlow.API")`.
  - `Application_MustNotDependOn_InfrastructureOrApi` — similar pattern.
  - `Infrastructure_MustNotDependOn_Api` — similar pattern.
    Each test asserts `result.IsSuccessful` and prints any failing types via FluentAssertions.

- [x] T051 [US3] Run `dotnet test` from the repo root. All three test projects must build and all listed tests must pass. If the API test fixture cannot reach SQL Server, set `TRACKFLOW_TEST_CONNECTION` to a working connection string and re-run.

**Checkpoint US3**: All three test projects run cleanly. Architecture rule violations are now blocked at test time.

---

## Phase 6: User Story 4 — Frontend scaffold renders (Priority: P3)

**Goal**: A developer can `cd frontend && npm run dev` and see a placeholder page with Design OS tokens and the three required fonts.

**Independent Test**: From the `frontend/` directory, `npm run dev`. Open the printed URL. Verify the heading is in Space Grotesk, body in Inter, the numeric sample in JetBrains Mono, and a violet accent is visible.

- [x] T052 [US4] Scaffold the frontend with Vite: from the repo root, run `npm create vite@latest frontend -- --template react-ts`. If the `frontend/` directory already exists and is empty, this should populate it. Then `cd frontend && npm install`. Verify `frontend/package.json` exists and lists `react`, `react-dom`, `typescript`, `vite`.

- [x] T053 [P] [US4] Install Tailwind CSS v4 in the frontend: `cd frontend && npm install -D tailwindcss @tailwindcss/vite`. Update `frontend/vite.config.ts` to add the plugin:

  ```ts
  import tailwindcss from "@tailwindcss/vite";
  export default defineConfig({
    plugins: [react(), tailwindcss()],
  });
  ```

- [x] T054 [P] [US4] Replace `frontend/src/index.css` (or create it) with:

  ```css
  @import "tailwindcss";
  @import "../../product-plan/design-system/tokens.css";
  ```

  Note the relative path uses `../../` to reach `product-plan/`. The `product-plan/design-system/tokens.css` file MUST NOT be modified.

- [x] T055 [P] [US4] Edit `frontend/index.html` `<head>` to add Google Fonts links (per `product-plan/design-system/fonts.md`):

  ```html
  <link rel="preconnect" href="https://fonts.googleapis.com" />
  <link rel="preconnect" href="https://fonts.gstatic.com" crossorigin />
  <link
    href="https://fonts.googleapis.com/css2?family=Inter:wght@400;500;600;700&family=JetBrains+Mono:wght@400;500&family=Space+Grotesk:wght@500;700&display=swap"
    rel="stylesheet"
  />
  ```

  Change `<title>` to `TrackFlow`.

- [x] T056 [US4] Replace `frontend/src/App.tsx` with a placeholder that uses the three fonts and the violet token. Exact content:

  ```tsx
  export default function App() {
    return (
      <div className="min-h-screen bg-slate-50 text-slate-900 p-8">
        <h1
          style={{ fontFamily: "Space Grotesk, sans-serif" }}
          className="text-3xl font-bold text-violet-600"
        >
          TrackFlow
        </h1>
        <p style={{ fontFamily: "Inter, sans-serif" }} className="mt-4">
          Foundation scaffold is alive. The backend lives at /api/v1.
        </p>
        <p
          style={{ fontFamily: "JetBrains Mono, monospace" }}
          className="mt-2 text-slate-600"
        >
          00:00:00
        </p>
      </div>
    );
  }
  ```

  Verify `cd frontend && npm run dev` starts a server and the page renders with all three fonts and a violet heading.

- [x] T057 [US4] Verify a `product-plan/` import resolves without modifying that directory. Add a single import to `frontend/src/main.tsx` (above the existing imports):
  ```ts
  // Verifies the product-plan/ import path is configured correctly.
  // This import has no runtime effect — it only validates the module resolves.
  import type {} from "../../product-plan/data-shapes/overview";
  ```
  Run `npm run dev` again — no error means the path is wired.

**Checkpoint US4**: All four user stories demonstrable independently.

---

## Phase 7: Polish & Cross-Cutting

**Purpose**: Final verification and cleanup. No new functionality.

- [x] T058 Run the full demo script from `specs/001-foundation/quickstart.md` (the "Demo script" section at the bottom). All six steps must succeed in order. This is the Definition of Done per Constitution / CLAUDE.md rule #12.

- [x] T059 [P] Update `CHANGELOG.md` at repo root (create if missing) with a single line: `- Spec 000 — Foundation: solution scaffold, EF Core + Identity + JWT, layer tests, frontend scaffold.` Per ROADMAP Operating Rule #10.

- [x] T060 [P] Mark the Spec 000 status as ✅ Complete in `ROADMAP.md` (change `**Status:** ☐ Not Started` to `**Status:** ✅ Complete` under the "Spec 000 — Foundation" heading).

---

## Dependencies & Execution Order

### Phase dependencies

- **Phase 1 (Setup, T001–T005)** — no dependencies; runs first.
- **Phase 2 (Foundational, T006–T038)** — depends on Phase 1; BLOCKS all user-story phases.
  - Inside Phase 2: Domain (T006–T008) → Application (T009–T022) → Infrastructure (T023–T033) → API (T034–T038). T033 (initial migration) needs T034 (API startup project) to already exist; do T034 before T033 if your `dotnet ef` invocation complains.
- **Phase 3 (US1)** — depends on Phase 2.
- **Phase 4 (US2)** — depends on Phase 2 (can run in parallel with Phase 3 once Phase 2 is complete).
- **Phase 5 (US3)** — depends on Phase 2 (can run in parallel with Phase 3 and Phase 4).
- **Phase 6 (US4)** — depends on Phase 1 only (frontend is independent of backend code).
- **Phase 7 (Polish)** — depends on Phases 3, 4, 5, 6 all complete.

### User story dependencies

| Story         | Depends on                                                        | Can begin after      |
| ------------- | ----------------------------------------------------------------- | -------------------- |
| US1 (P1, MVP) | Phase 2                                                           | T038 commits cleanly |
| US2 (P2)      | Phase 2                                                           | T038 commits cleanly |
| US3 (P3)      | Phase 2 + US1 + US2 code merged (tests reference the controllers) | T041 commits cleanly |
| US4 (P3)      | Phase 1                                                           | T005 commits cleanly |

### Parallel opportunities

- T002, T003, T004 (Setup files) — independent files, can be authored in parallel.
- T007, T008 (Domain types) — independent files.
- T010–T019 (DTOs, validator skeletons, interface declarations) — all in different files, no inter-dependencies.
- T024, T026, T027, T028 (small Infrastructure types: `ApplicationUser`, `JwtOptions`, `CorsOptions`, `SystemClock`) — independent files.
- T035, T036 (appsettings files) — independent files.
- T044, T046, T049, T050 — tests are in different test projects and different files.
- T053, T054, T055 (frontend config) — independent files.
- US4 (Phase 6) can run fully in parallel with backend US1/US2/US3.

### Parallel example: Phase 2 Application DTOs

```text
# Once T009 commits, the following can all be authored in parallel:
Task: T010 RegisterRequest record  → src/TrackFlow.Application/Auth/Dtos/RegisterRequest.cs
Task: T011 LoginRequest record     → src/TrackFlow.Application/Auth/Dtos/LoginRequest.cs
Task: T012 AuthResponse record     → src/TrackFlow.Application/Auth/Dtos/AuthResponse.cs
Task: T013 WhoAmIResponse record   → src/TrackFlow.Application/Auth/Dtos/WhoAmIResponse.cs
Task: T014 HealthResponse record   → src/TrackFlow.Application/Health/Dtos/HealthResponse.cs
```

---

## Implementation Strategy

### MVP First (User Story 1 only)

1. Complete Phase 1 (Setup).
2. Complete Phase 2 (Foundational) — required for any user story.
3. Complete Phase 3 (US1 — `/api/v1/health` returns 200).
4. **STOP and VALIDATE**: run the API, curl `/api/v1/health`, see `database.connected: true`. This is the demonstrable MVP slice of Foundation.

### Incremental delivery

1. MVP (Phases 1–3) → demonstrable.
2. Add US2 (Phase 4) — register/login/whoami flow works.
3. Add US3 (Phase 5) — `dotnet test` runs all three test projects.
4. Add US4 (Phase 6) — frontend dev server renders.
5. Polish (Phase 7) — demo script + changelog + roadmap status.

### Parallel team strategy

| Developer | Lane                                    |
| --------- | --------------------------------------- |
| A         | US1 (HealthController) + Phase 7 polish |
| B         | US2 (AuthController, WhoAmIController)  |
| C         | US3 (all three test projects)           |
| D         | US4 (frontend scaffold)                 |

All four can start as soon as Phase 2 closes. Phase 1 + Phase 2 should be done by a single developer (B is fine) to avoid project-file merge conflicts.

---

## Format Validation

Every task above conforms to the required format:

- ✅ Begins with `- [ ]` checkbox
- ✅ Has a sequential `T###` ID (T001 → T060)
- ✅ Includes `[P]` only when parallelizable (different files, no deps on incomplete tasks)
- ✅ Includes `[US1]`/`[US2]`/`[US3]`/`[US4]` story label only inside user-story phases; Setup/Foundational/Polish tasks omit the label (some Foundational tasks use the convenience marker `[US-ALL]` because every story depends on them)
- ✅ Description names the exact file path or command
- ✅ One file per task, one commit per task

## Summary

- **Total tasks**: 60 (T001 through T060)
- **Phase 1 — Setup**: 5 tasks (T001–T005)
- **Phase 2 — Foundational**: 33 tasks (T006–T038)
- **Phase 3 — US1 (P1, MVP)**: 1 task (T039)
- **Phase 4 — US2 (P2)**: 3 tasks (T040–T042)
- **Phase 5 — US3 (P3)**: 9 tasks (T043–T051)
- **Phase 6 — US4 (P3)**: 6 tasks (T052–T057)
- **Phase 7 — Polish**: 3 tasks (T058–T060)

Suggested MVP scope: Phases 1 + 2 + 3 only (T001 → T039, 39 tasks). After that, all four stories are independent and can land in any order.
