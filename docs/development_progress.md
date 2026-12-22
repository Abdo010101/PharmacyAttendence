# Development Progress — Pharmacy Attendance

Last updated: 2026-12-22 (session end)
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

### TC-SEC-01 RBAC/tenant isolation tests (2026-12-22)
- Added `GET /api/v1/branches/{id}` (ManagerOrOwner) so the literal TC-SEC-01 scenario
  from `docs/SRS.md` §(Tenant isolation feature) is testable end-to-end; cross-org
  lookups resolve as `NOT_FOUND` via the existing `ITenantEntity` EF global query filter.
- Made the EF Core provider and Hangfire switchable via config (`Database:Provider`,
  `Hangfire:Enabled`), read eagerly in `Infrastructure.DependencyInjection.AddInfrastructure`
  and `Api/Program.cs`, so the API host can start/stop with no live PostgreSQL instance.
  Defaults are unchanged (Npgsql, Hangfire enabled) for every real environment.
- Added `PharmacyAttendance.Api.Tests` infrastructure (`ApiTestFactory`, a
  `WebApplicationFactory<Program>`) that boots the real API host against an isolated
  in-memory SQLite database with Hangfire disabled — switched on via real process
  environment variables set before the host builds, since config added through
  `WebApplicationFactory`'s own `ConfigureAppConfiguration`/`ConfigureServices` hooks
  runs too late to be seen by `Program.cs`'s own eager `configuration[...]` reads.
- Added `TenantIsolationAndRbacTests` (7 tests) covering NFR-SEC-003/DI-3: the literal
  TC-SEC-01 scenario (owner A gets 404 on org B's branch), same-org access still works,
  branch list never leaks another org's rows, cross-org mutation (`reset-device`) is
  blocked with 404, Employee/Manager roles get 403 creating a branch (OwnerOnly), and
  an unauthenticated caller gets 401.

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

### Backend (2026-12-22 session)
- `backend/src/PharmacyAttendance.Application/Common/Interfaces/IBranchService.cs` (added `GetByIdAsync`)
- `backend/src/PharmacyAttendance.Infrastructure/Services/BranchService.cs` (added `GetByIdAsync`)
- `backend/src/PharmacyAttendance.Api/Controllers/BranchesController.cs` (added `GET /api/v1/branches/{id}`)
- `backend/src/PharmacyAttendance.Infrastructure/DependencyInjection.cs` (`Database:Provider`, `Hangfire:Enabled` switches)
- `backend/src/PharmacyAttendance.Infrastructure/PharmacyAttendance.Infrastructure.csproj` (added `Microsoft.EntityFrameworkCore.Sqlite`)
- `backend/src/PharmacyAttendance.Api/Program.cs` (Hangfire dashboard mapping now conditional)
- `backend/tests/PharmacyAttendance.Api.Tests/ApiTestFactory.cs` (new)
- `backend/tests/PharmacyAttendance.Api.Tests/TenantIsolationAndRbacTests.cs` (new)
- `backend/tests/PharmacyAttendance.Api.Tests/PharmacyAttendance.Api.Tests.csproj` (added `Microsoft.AspNetCore.Mvc.Testing`, `Microsoft.Data.Sqlite`)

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
| Branch/employee basics | Partial | Create/list/get-by-id branch, create employee+invite, reset device implemented |
| EF migration | Created, not applied | InitialCreate generated; no local DB verified in this session |
| Tenant/RBAC hardening | Partial | Global filter + basic policies; TC-SEC-01-style tests now in place for branches/employees |
| Attendance engine (§6) | Not started | P2/M2 |
| Flutter feature implementation | Not started | Only scaffold/folder structure |
| Tests | Partial | 2 domain tests + 7 API RBAC/tenant integration tests pass; no attendance/engine tests yet |

## 4. Tests Executed and Their Results

Executed on 2026-12-22 from `backend/` (`.NET 10 SDK` installed via apt for this session — none was preinstalled):

| Command | Result |
|---|---|
| `dotnet build PharmacyAttendance.slnx` | **PASS** — 0 errors, warnings only (transitive vulnerable packages: `System.Security.Cryptography.Pkcs/Xml`, `Microsoft.Bcl.Cryptography`, `System.Text.Json`, and now also `SQLitePCLRaw.lib.e_sqlite3` from the new test-only SQLite dependency) |
| `dotnet test PharmacyAttendance.slnx` | **PASS** — `PharmacyAttendance.Domain.Tests`: 2 passed. `PharmacyAttendance.Api.Tests`: 7 passed (TC-SEC-01-style RBAC/tenant isolation tests), 0 failed, 0 skipped. |
| `flutter analyze/test` | **Not run** (no Flutter files touched this session) |

Previously executed on 2026-11-23: build PASS, 2 domain tests passed, `Api.Tests` had no tests discovered.

## 5. Known Bugs and Unresolved Issues

- **No DB applied/verified:** migration exists but was not applied to a live PostgreSQL instance.
- **Tenant filter caveat:** global query filter uses `ICurrentUser.OrganizationId`; services still must explicitly scope by org and handle unauthenticated/system contexts carefully.
- **Auth hardening incomplete:** no rate limiting (NFR-SEC-006), no `X-Device-Id` enforcement middleware, no full device-binding semantics for all attendance endpoints.
- **JWT dev key ephemeral:** if `Jwt:RsaPrivateKeyPem` not configured, RSA key is generated in memory; tokens invalid after restart. Configure persistent key before real environments.
- **Vulnerable transitive packages:** warnings for `System.Security.Cryptography.Pkcs/Xml`, `Microsoft.Bcl.Cryptography`, `System.Text.Json`, and (test-only) `SQLitePCLRaw.lib.e_sqlite3`; remediate during hardening.
- **No local dotnet SDK preinstalled:** this session's sandbox had no .NET SDK at all; installed `dotnet-sdk-10.0` via `apt-get` (available in Ubuntu 24.04's `noble-updates` repo) to build/test. A fresh sandbox will need this again unless the environment image is updated to include it.
- **Mobile default template:** `apps/mobile/lib/main.dart` still Flutter counter app; SRS mobile features not started.
- **Invite/employee flows incomplete:** no invite regenerate, no employee list/detail/edit/deactivate, no branch edit/deactivate, no manager-branch scope checks beyond basic role check.
- **No OpenAPI security scheme polish:** Swagger works but auth header/device header documentation not finalized.

## 6. Pending Tasks

### Immediate P1/M1
- [ ] Apply InitialCreate migration to local Postgres and smoke-test auth endpoints.
- [ ] Extend integration tests (WebApplicationFactory + SQLite) to cover register/login/refresh/activate flows, not just branches/employees RBAC+tenant isolation.
- [ ] Add rate limiting for login/activate/events (NFR-SEC-006).
- [ ] Enforce `X-Device-Id` for attendance-role protected endpoints.
- [ ] Add invite regenerate, employee list/get/edit/deactivate, branch edit/deactivate.
- [ ] Add `/app/config`, `/me` contract alignment to SRS §10.2/10.3 as needed.
- [ ] Add audit log entity/service for auth/admin actions.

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
4. ~~Add integration test project setup~~ **Done 2026-12-22:** `WebApplicationFactory<Program>` + SQLite strategy added (`ApiTestFactory`); TC-SEC-01 (org A cannot access org B resource) and related RBAC tests implemented in `TenantIsolationAndRbacTests`.
5. **Harden auth:** add rate limiting, `X-Device-Id` validation, persistent RSA key config, and Swagger security definitions.
6. **Continue P1 endpoints:** invite regenerate (`POST /employees/{id}/invite`), employee list/edit/deactivate, branch edit/deactivate per SRS §10.2.
7. **After P1 stabilizes, start P2:** implement `attendance-engine` as pure C# domain service with §6 test vectors in `packages/geo_rules`.

## 8. Notes for Next Session

- Read `docs/SRS.md` selectively by milestone; do not reload entire file.
- Check `AGENTS.md` for commands/conventions and `development_progress.md` for current state.
- Current approved deviations/defaults: ASP.NET/Hangfire instead of NestJS/BullMQ; Android-first delivery priority; OI-1..14 defaults accepted unless user changes them.
- `Infrastructure.AddInfrastructure` now reads `Database:Provider` (Npgsql/Sqlite) and `Hangfire:Enabled` from configuration, defaulting to production behavior (Npgsql, Hangfire on) when unset. Integration tests flip both via real process environment variables (`Database__Provider`, `Hangfire__Enabled`) set *before* the test host is built — config supplied through `WebApplicationFactory`'s own `ConfigureAppConfiguration`/`ConfigureServices` hooks runs too late for `Program.cs`'s own eager reads of these keys to see it.
- This sandbox had no .NET SDK preinstalled; `dotnet-sdk-10.0` was installed via `apt-get` this session (Ubuntu 24.04 `noble-updates` repo has it). A fresh sandbox will need the same step.
- Recommended next task: rate limiting for login/activate/events (NFR-SEC-006), or `X-Device-Id` enforcement middleware — both are small, self-contained, and need no external services.
