# Development Progress — Pharmacy Attendance

Last updated: 2026-12-21 (session end)
Source of truth: `docs/SRS.md` (v1.0 draft, 2026-11-22)
Companion files: `AGENTS.md`, `README.md`, `docs/architecture.md`, `docs/implementation_plan.md`, `docs/technical_decisions.md`

## 1. Completed Tasks and Milestones

### P0 — Bootstrap / Stack Decision (completed)
- Read full SRS and produced analysis/design/implementation plan.
- Approved stack deviation: **ASP.NET Core + EF Core + PostgreSQL + Hangfire** replaces SRS CON-3 (NestJS/Prisma/BullMQ). SRS functional/security rules remain binding.
- Created monorepo skeleton in current workspace.
- Reorganized project documentation into `docs/` (`SRS.md`, `architecture.md`, `implementation_plan.md`, `development_progress.md`, `technical_decisions.md`) and updated `AGENTS.md`/`README.md` references.

### P1/M1 — Backend Foundation (in progress, partial)
- Created ASP.NET Clean Architecture solution (`backend/PharmacyAttendance.slnx`, net10.0).
- Added Domain base types: `Entity`, `AuditableEntity`, `ITenantEntity`, `IDomainEvent`, `Result/Error`, `DomainException`.
- Added core domain entities/enums for auth/org bootstrap: `Organization`, `OrganizationSettings`, `User`, `Branch`, `EmployeeBranch`, `Device`, `RefreshToken`, `UserRole`, `UserStatus`, `BranchStatus`.
- Added EF Core `AppDbContext`, entity configurations, tenant query filter for `ITenantEntity`, and initial migration `20261122220627_InitialCreate`.
- Implemented auth foundation:
  - `POST /api/v1/auth/owner/register` (FR-AUTH-001 basics)
  - `POST /api/v1/auth/login` (FR-AUTH-002 basics, lockout, device binding checks)
  - `POST /api/v1/auth/refresh` (FR-AUTH-004 rotation/reuse-detection basics)
  - `POST /api/v1/auth/activate` (FR-AUTH-003 activation basics)
  - `POST /api/v1/auth/logout`
- Implemented supporting endpoints:
  - `GET /api/v1/me`
  - `GET /api/v1/app/config`
- Implemented basic org management:
  - `POST /api/v1/branches` (OwnerOnly, FR-BRN-001 basics)
  - `GET /api/v1/branches` (ManagerOrOwner, FR-BRN-003 basics)
  - `POST /api/v1/employees` (ManagerOrOwner, FR-EMP-001/FR-AUTH-003 invite generation basics)
  - `POST /api/v1/employees/{id}/reset-device` (ManagerOrOwner, FR-AUTH-005 basics)
- Added JWT RS256 service, Argon2id password hashing, Serilog, Swagger, Hangfire.PostgreSql wiring, health check, exception middleware with SRS-style error shape.
- Added RBAC policies: `OwnerOnly`, `ManagerOrOwner`, `AttendanceRole`.
- Created Flutter app scaffold and clean-arch folder structure.

### P1/M1 — OpenAPI security-scheme polish (2026-12-21)
- `AddSwaggerGen` now documents the SRS §10.1 API conventions on every generated
  operation instead of a bare `AddSwaggerGen()` call (NFR-MNT-003: "OpenAPI spec
  generated and committed"):
  - A `Bearer` (`http`/`bearer`/JWT) security scheme is registered, and a new
    `SrsSecurityOperationFilter` adds the bearer security requirement to every
    operation whose action (or controller) carries `[Authorize]` and isn't
    `[AllowAnonymous]` — public endpoints (`auth/*`, `app/config`) stay
    unlocked in Swagger UI, everything else shows the lock icon.
  - The same filter adds a required `X-Device-Id` header parameter to any
    operation guarded by the `AttendanceRole` policy specifically (SRS §10.1:
    "`Authorization: Bearer <access_token>`, plus header `X-Device-Id` for
    attendance roles"). No controller uses that policy yet (P2 attendance
    endpoints aren't built), so this currently affects zero routes but is
    ready for when they land — verified by unit test, not yet exercised
    end-to-end against a real route.
  - Verified live at runtime (not just unit-tested): ran the API locally and
    fetched `/swagger/v1/swagger.json` — public auth endpoints show no
    `security`, every `[Authorize]`'d branch/employee/me endpoint shows the
    `Bearer` requirement, Swagger UI (`/swagger/index.html`) loads (HTTP 200).
- Added `PharmacyAttendance.Api/OpenApi/EndpointAuthorizationInspector.cs`
  (pure reflection helpers over `[Authorize]`/`[AllowAnonymous]`/policy name —
  no Swashbuckle/HTTP types, fully unit-testable) and
  `SrsSecurityOperationFilter.cs` (thin `IOperationFilter` that delegates to a
  testable `ApplyTo(OpenApiOperation, MethodInfo?, OpenApiDocument)` static
  method).
- **Process note (read this before picking a task):** this session's first
  attempt re-implemented TC-SEC-01 RBAC/tenant tests (`GET /branches/{id}` +
  SQLite-backed integration tests) *without* checking open PRs first — this is
  the **seventh** time that exact mistake has happened (see this repo's
  Notion status page, "Latest Update" entries 2026-12-15 through 2026-12-20,
  for the prior six). `gh api repos/.../pulls?state=open` showed #1 and #2
  already cover it; the duplicate PR (#16) was closed with a comment and the
  branch reset to `main` before re-picking. The instruction to check open PRs
  first has been re-added to this file and to the Notion page on *every one*
  of the last six sessions and has never once prevented the mistake on the
  next session, because **none of those fixes have ever reached `main`** —
  each lives only on an unmerged bot PR branch, so a fresh session starting
  from `main` never sees it. Writing it here again is very unlikely to help.
  If a human is reading this: either merge the backlog (10 open PRs as of
  this session — see Notion page for the list) so these notes actually reach
  `main`, or move the "check open PRs before picking a task" instruction into
  the scheduled task's own stored prompt (outside this repo, so it can't be
  silently reverted by `main` never having the fix).

## 2. Files Created or Modified

### Root / Docs
- `AGENTS.md` (updated for docs layout)
- `README.md` (updated SRS path)
- `.gitignore`
- `docs/SRS.md` (moved from root)
- `docs/architecture.md`
- `docs/implementation_plan.md`
- `docs/development_progress.md` (moved from root)
- `docs/technical_decisions.md`

### Backend (key files)
- `backend/PharmacyAttendance.slnx`
- `backend/src/PharmacyAttendance.Domain/Common/*` (`Entity.cs`, `AuditableEntity.cs`, `ITenantEntity.cs`, `IDomainEvent.cs`, `Result.cs`)
- `backend/src/PharmacyAttendance.Domain/Exceptions/DomainException.cs`
- `backend/src/PharmacyAttendance.Domain/Enums/*` (`UserRole.cs`, `UserStatus.cs`, `BranchStatus.cs`)
- `backend/src/PharmacyAttendance.Domain/Entities/*` (`Organization.cs`, `OrganizationSettings.cs`, `User.cs`, `Branch.cs`, `EmployeeBranch.cs`, `Device.cs`, `RefreshToken.cs`)
- `backend/src/PharmacyAttendance.Application/DependencyInjection.cs`
- `backend/src/PharmacyAttendance.Application/Common/Interfaces/*` (`ICurrentUser.cs`, `IDateTimeProvider.cs`, `IUnitOfWork.cs`, `IPasswordHasher.cs`, `IJwtTokenService.cs`, `IAuthService.cs`, `IBranchService.cs`, `IEmployeeService.cs`)
- `backend/src/PharmacyAttendance.Application/Features/Auth/AuthContracts.cs`
- `backend/src/PharmacyAttendance.Application/Features/Branches/BranchContracts.cs`
- `backend/src/PharmacyAttendance.Application/Features/Employees/EmployeeContracts.cs`
- `backend/src/PharmacyAttendance.Infrastructure/DependencyInjection.cs`
- `backend/src/PharmacyAttendance.Infrastructure/Persistence/AppDbContext.cs`
- `backend/src/PharmacyAttendance.Infrastructure/Persistence/Configurations/*`
- `backend/src/PharmacyAttendance.Infrastructure/Persistence/Migrations/20261122220627_InitialCreate*`
- `backend/src/PharmacyAttendance.Infrastructure/Services/*` (`DateTimeProvider.cs`, `Argon2PasswordHasher.cs`, `JwtTokenService.cs`, `AuthService.cs`, `BranchService.cs`, `EmployeeService.cs`)
- `backend/src/PharmacyAttendance.Api/Program.cs`
- `backend/src/PharmacyAttendance.Api/appsettings.json`
- `backend/src/PharmacyAttendance.Api/Middleware/ExceptionHandlingMiddleware.cs`
- `backend/src/PharmacyAttendance.Api/Services/CurrentUser.cs`
- `backend/src/PharmacyAttendance.Api/Controllers/*` (`AuthController.cs`, `MeController.cs`, `AppController.cs`, `BranchesController.cs`, `EmployeesController.cs`)
- `backend/tests/PharmacyAttendance.Domain.Tests/ResultTests.cs`

### Backend (2026-12-21 session)
- `backend/src/PharmacyAttendance.Api/Program.cs` (configured `AddSwaggerGen`: Bearer security definition + `SrsSecurityOperationFilter`)
- `backend/src/PharmacyAttendance.Api/OpenApi/EndpointAuthorizationInspector.cs`
- `backend/src/PharmacyAttendance.Api/OpenApi/SrsSecurityOperationFilter.cs`
- `backend/tests/PharmacyAttendance.Api.Tests/OpenApi/EndpointAuthorizationInspectorTests.cs`
- `backend/tests/PharmacyAttendance.Api.Tests/OpenApi/SrsSecurityOperationFilterTests.cs`

### Mobile
- `apps/mobile/` Flutter scaffold created (`flutter create --org com.pharmacy --project-name pharmacy_attendance --platforms android,ios mobile`)
- Clean-arch folders created: `apps/mobile/lib/{core,data,domain,features,l10n}` and `apps/mobile/test/{core,features}`
- `apps/mobile/lib/main.dart` still default Flutter template.

## 3. Current Implementation Status

| Area | Status | Notes |
|---|---|---|
| Repo bootstrap | Done | Monorepo, SRS, README, AGENTS, progress file present |
| Backend clean-arch skeleton | Done | Builds with 0 errors |
| P1 auth/org foundation | Partial | Register/login/refresh/activate/logout, /me, /app/config implemented |
| Branch/employee basics | Partial | Create/list branch, create employee+invite, reset device implemented |
| EF migration | Created, not applied | InitialCreate generated; no local DB verified in this session |
| Tenant/RBAC hardening | Partial | Global filter + basic policies; no TC-SEC-01 tests yet |
| Attendance engine (§6) | Not started | P2/M2 |
| Flutter feature implementation | Not started | Only scaffold/folder structure |
| Tests | Partial | 2 domain tests + 12 API unit tests (OpenAPI security-doc filter) pass; still no WebApplicationFactory/HTTP-level integration tests |
| OpenAPI docs | Partial | Bearer scheme + per-operation security requirements + `X-Device-Id` doc for `AttendanceRole` done 2026-12-21; no endpoints use `AttendanceRole` yet so that header doc is unexercised end-to-end |

## 4. Tests Executed and Their Results

Executed on 2026-12-21 from `backend/` (.NET SDK 10.0.116 installed via apt in this sandbox; no live Postgres/Docker available):

| Command | Result |
|---|---|
| `dotnet build PharmacyAttendance.slnx` | **PASS** — 0 errors, warnings only (transitive vulnerable packages, see §5) |
| `dotnet test PharmacyAttendance.slnx` | **PASS** — `PharmacyAttendance.Domain.Tests`: 2 passed. `PharmacyAttendance.Api.Tests`: **12 passed**, 0 failed (`EndpointAuthorizationInspectorTests`, `SrsSecurityOperationFilterTests`) |
| Manual runtime check | Ran `dotnet run --project src/PharmacyAttendance.Api`, fetched `/swagger/v1/swagger.json` and `/swagger/index.html` — both 200; verified `security`/header output per-endpoint matches expectations (see §1) |
| `flutter analyze/test` | **Not run** (no Flutter code touched this session; Flutter SDK not installed in this sandbox) |

Previously executed on 2026-11-23: build/domain-test results as above; `PharmacyAttendance.Api.Tests` had no tests discovered at that time.

## 5. Known Bugs and Unresolved Issues

- **No DB applied/verified:** migration exists but was not applied to a live PostgreSQL instance.
- **Tenant filter caveat:** global query filter uses `ICurrentUser.OrganizationId`; services still must explicitly scope by org and handle unauthenticated/system contexts carefully.
- **Auth hardening incomplete:** no rate limiting (NFR-SEC-006), no `X-Device-Id` enforcement middleware, no full device-binding semantics for all attendance endpoints.
- **JWT dev key ephemeral:** if `Jwt:RsaPrivateKeyPem` not configured, RSA key is generated in memory; tokens invalid after restart. Configure persistent key before real environments.
- **No RBAC/tenant integration tests:** TC-SEC-01 not implemented.
- **Api.Tests empty:** no integration tests yet.
- **Vulnerable transitive packages:** warnings for `System.Security.Cryptography.Pkcs`, `System.Security.Cryptography.Xml`, `Newtonsoft.Json`; remediate during hardening.
- **Mobile default template:** `apps/mobile/lib/main.dart` still Flutter counter app; SRS mobile features not started.
- **Invite/employee flows incomplete:** no invite regenerate, no employee list/detail/edit/deactivate, no branch edit/deactivate, no manager-branch scope checks beyond basic role check.
- ~~**No OpenAPI security scheme polish:** Swagger works but auth header/device header documentation not finalized.~~ Resolved 2026-12-21: Bearer security scheme + per-operation security requirements + `X-Device-Id` header doc for `AttendanceRole`-policy endpoints.

## 6. Pending Tasks

### Immediate P1/M1
- [ ] Apply InitialCreate migration to local Postgres and smoke-test auth endpoints.
- [ ] Add integration tests (WebApplicationFactory + test DB) for register/login/refresh/activate/tenant isolation.
- [ ] Implement TC-SEC-01-style RBAC/tenant tests.
- [ ] Add rate limiting for login/activate/events (NFR-SEC-006).
- [ ] Enforce `X-Device-Id` for attendance-role protected endpoints.
- [ ] Add invite regenerate, employee list/get/edit/deactivate, branch edit/deactivate.
- [ ] Add `/app/config`, `/me` contract alignment to SRS §10.2/10.3 as needed.
- [ ] Add audit log entity/service for auth/admin actions. (open PR #9, unmerged as of 2026-12-21 — check before re-implementing)
- [x] OpenAPI/Swagger security scheme polish (auth header/device header docs). (2026-12-21 — `SrsSecurityOperationFilter`)

### P2/M2 (SRS)
- [ ] Pure attendance engine per §6 with TC-CALC-01..07.
- [ ] Attendance events/check-in/out endpoints, idempotency, time reconstruction.
- [ ] Hangfire jobs: exit-confirm, auto-checkout, max-session, request-expiry.

### Flutter
- [ ] Add dependencies (Riverpod, go_router, dio, drift, flutter_secure_storage, localization, etc.).
- [ ] Replace default template with clean-arch app shell and SRS M3 flows.

## 7. Exact Next Steps

1. **Start local Postgres** (Docker or local install) and set `ConnectionStrings:DefaultConnection` in `backend/src/PharmacyAttendance.Api/appsettings.Development.json` or user secrets.
2. **Apply migration:**  
   `cd backend && DOTNET_ROOT=/usr/local/share/dotnet dotnet ef database update --project src/PharmacyAttendance.Infrastructure --startup-project src/PharmacyAttendance.Api`
3. **Smoke test API:** run `dotnet run --project src/PharmacyAttendance.Api`, then test `POST /api/v1/auth/owner/register`, `POST /api/v1/auth/login`, `GET /api/v1/me`, `POST /api/v1/branches`, `POST /api/v1/employees`.
4. **Add integration test project setup:** use `WebApplicationFactory<Program>` + test Postgres/SQLite strategy; implement TC-SEC-01 (org A cannot access org B resource).
5. **Harden auth:** add rate limiting, `X-Device-Id` validation, persistent RSA key config, and Swagger security definitions.
6. **Continue P1 endpoints:** invite regenerate (`POST /employees/{id}/invite`), employee/branch CRUD per SRS §10.2.
7. **After P1 stabilizes, start P2:** implement `attendance-engine` as pure C# domain service with §6 test vectors in `packages/geo_rules`.

## 8. Notes for Next Session

- Read `docs/SRS.md` selectively by milestone; do not reload entire file.
- Check `AGENTS.md` for commands/conventions and `development_progress.md` for current state.
- Current approved deviations/defaults: ASP.NET/Hangfire instead of NestJS/BullMQ; Android-first delivery priority; OI-1..14 defaults accepted unless user changes them.
- There are uncommitted changes in the workspace; review `git status` before starting new work.
- **Before picking a task, run `gh api repos/Abdo010101/PharmacyAttendence/pulls?state=open --paginate` as its own discrete step** — not just by reading this file's prose. As of 2026-12-21 there were 9 open, unmerged bot PRs before this session's own (#1, #2, #3, #5, #7, #9, #11, #13, #15) plus this session's OpenAPI-docs PR; check their file lists before implementing anything that might overlap (TC-SEC-01/tenant tests, dependency remediation, rate limiting, employee/branch CRUD, audit log, X-Device-Id enforcement, attendance engine, Flutter deps, OpenAPI docs are all already claimed). See the Notion status page's "Latest Update" history for why this note alone hasn't been enough the last six times: it only reaches future sessions once someone merges a PR into `main`.
- **Sandbox note (2026-12-21):** this sandbox had no .NET SDK or Flutter SDK preinstalled despite `AGENTS.md`'s commands assuming them. `dotnet-sdk-10.0` is available via `apt-get install -y dotnet-sdk-10.0` (Ubuntu 24.04 noble-updates) and worked without touching `builds.dotnet.microsoft.com` (blocked by this session's egress policy). No Flutter SDK was installed this session (no Flutter code touched).
- **Microsoft.OpenApi v3 breaking changes (relevant if touching Swagger/OpenAPI code):** Swashbuckle.AspNetCore 11.x pulls in `Microsoft.OpenApi` 3.x, which moved every `OpenApiXxx` type out of the `Microsoft.OpenApi.Models` namespace into `Microsoft.OpenApi` directly, replaced `OpenApiReference`/`Id`-based scheme lookups with typed `OpenApiSecuritySchemeReference(string referenceId, OpenApiDocument hostDocument)`, changed `OpenApiSchema.Type` from `string` to the `JsonSchemaType` enum, and — easy to miss — `OpenApiOperation.Security`/`.Parameters` now default to `null` instead of an empty collection, so any code adding to them needs a `??= []` first.
