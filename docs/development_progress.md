# Development Progress — Pharmacy Attendance

Last updated: 2026-12-28 (session end)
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

### P1/M1 — Branch detail/edit/deactivate + first integration tests (completed, 2026-12-28)
- Implemented FR-BRN-002 (`GET/PATCH /api/v1/branches/{id}`, `POST /api/v1/branches/{id}/deactivate`, all OwnerOnly). `GetByIdAsync`/`UpdateAsync`/`DeactivateAsync` added to `IBranchService`/`BranchService`; relies on the existing tenant query filter, so a branch belonging to another organization is a 404 rather than a 403 (matches TC-SEC-01).
- Stood up the first ASP.NET Core integration test project: `WebApplicationFactory<Program>` + a shared SQLite in-memory connection (`Microsoft.AspNetCore.Mvc.Testing`, `Microsoft.EntityFrameworkCore.Sqlite`). `AppDbContext` registration and Hangfire's `UsePostgreSqlStorage` wiring are now conditional (`AddInfrastructure(..., enableHangfire, registerDbContext)`), both disabled when `IWebHostEnvironment.EnvironmentName == "Testing"` — `UsePostgreSqlStorage` connects eagerly (schema install) and throws immediately without a live Postgres, so it has to be skippable at the registration level, not just swappable afterward.
- Added `PharmacyAttendance.Api.Tests/BranchesEndpointTests.cs` (4 tests, all passing): `TC_SEC_01_OwnerOfOrgA_GetBranchOfOrgB_Returns404` (first TC-SEC-01 automated test), `FR_BRN_002_Owner_CanGetEditAndDeactivateOwnBranch`, `RBAC_Employee_CannotGetBranchDetail`, `RBAC_Unauthenticated_GetBranchDetail_Returns401`.
- Environment note: this sandbox had no .NET SDK preinstalled and `builds.dotnet.microsoft.com` (the official install script's target) is blocked by the network policy here. Installed `dotnet-sdk-10.0` via Ubuntu's own apt repo + Microsoft's `packages.microsoft.com` apt feed instead (`apt-get install -y dotnet-sdk-10.0`, resolves to 10.0.116, /usr/bin/dotnet) — works and matches `net10.0`. Future sessions on a fresh sandbox will need to redo this if the SDK isn't baked into the image.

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

### Backend — 2026-12-28 session
- `backend/src/PharmacyAttendance.Application/Common/Interfaces/IBranchService.cs` (added `GetByIdAsync`/`UpdateAsync`/`DeactivateAsync`)
- `backend/src/PharmacyAttendance.Infrastructure/Services/BranchService.cs` (implemented the three methods + shared `ValidateFields` helper)
- `backend/src/PharmacyAttendance.Api/Controllers/BranchesController.cs` (`GET/PATCH /branches/{id}`, `POST /branches/{id}/deactivate`)
- `backend/src/PharmacyAttendance.Infrastructure/DependencyInjection.cs` (`AddInfrastructure` gained `enableHangfire`/`registerDbContext` flags)
- `backend/src/PharmacyAttendance.Api/Program.cs` (skips Hangfire + the Npgsql `AppDbContext` registration, and the Hangfire dashboard route, in the `Testing` environment)
- `backend/tests/PharmacyAttendance.Api.Tests/PharmacyAttendance.Api.Tests.csproj` (added `Microsoft.AspNetCore.Mvc.Testing`, `Microsoft.EntityFrameworkCore.Sqlite`)
- `backend/tests/PharmacyAttendance.Api.Tests/Infrastructure/ApiWebApplicationFactory.cs` (new)
- `backend/tests/PharmacyAttendance.Api.Tests/Infrastructure/TestDataFactory.cs` (new)
- `backend/tests/PharmacyAttendance.Api.Tests/BranchesEndpointTests.cs` (new, 4 tests)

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
| Branch/employee basics | Partial | Branch create/list/detail/edit/deactivate (FR-BRN-001/002/003) done; employee create+invite, reset device implemented; employee list/get/edit/deactivate and invite regenerate still pending |
| EF migration | Created, not applied | InitialCreate generated; no local DB verified in this session |
| Tenant/RBAC hardening | Partial | Global filter + basic policies; TC-SEC-01 now covered for branches (`GET /branches/{id}`) — not yet for employees or other resources |
| Attendance engine (§6) | Not started | P2/M2 |
| Flutter feature implementation | Not started | Only scaffold/folder structure |
| Tests | Minimal | 2 domain tests + 4 API integration tests pass (first `WebApplicationFactory`+SQLite test harness); no DB-level/auth-flow integration tests yet |

## 4. Tests Executed and Their Results

Executed on 2026-11-23 from `backend/`:

| Command | Result |
|---|---|
| `dotnet build PharmacyAttendance.slnx` | **PASS** — 0 errors, warnings only (transitive vulnerable packages: System.Security.Cryptography.Pkcs/Xml, Newtonsoft.Json) |
| `dotnet test PharmacyAttendance.slnx` | **PASS** — `PharmacyAttendance.Domain.Tests`: 2 passed, 0 failed, 0 skipped. `PharmacyAttendance.Api.Tests`: no tests discovered. |
| `flutter analyze/test` | **Not run** (mobile not implemented yet) |

Executed on 2026-12-28 from `backend/` (.NET 10 SDK installed via apt in this session — see §5):

| Command | Result |
|---|---|
| `dotnet build PharmacyAttendance.slnx` | **PASS** — 0 errors. Same transitive-vulnerability warnings as before, now also covering `System.Text.Json` 11.0.0 and `Microsoft.Bcl.Cryptography` 10.0.2 (both high severity) and `SQLitePCLRaw.lib.e_sqlite3` 2.1.11 (test project only) — still unremediated; good candidate for the next session. |
| `dotnet test PharmacyAttendance.slnx` | **PASS** — `PharmacyAttendance.Domain.Tests`: 2 passed. `PharmacyAttendance.Api.Tests`: 4 passed (`TC_SEC_01_OwnerOfOrgA_GetBranchOfOrgB_Returns404`, `FR_BRN_002_Owner_CanGetEditAndDeactivateOwnBranch`, `RBAC_Employee_CannotGetBranchDetail`, `RBAC_Unauthenticated_GetBranchDetail_Returns401`). |
| `flutter analyze/test` | **Not run** (no Flutter code touched this session; Flutter SDK is also not installed in this sandbox) |

## 5. Known Bugs and Unresolved Issues

- **No DB applied/verified:** migration exists but was not applied to a live PostgreSQL instance.
- **Tenant filter caveat:** global query filter uses `ICurrentUser.OrganizationId`; services still must explicitly scope by org and handle unauthenticated/system contexts carefully.
- **Auth hardening incomplete:** no rate limiting (NFR-SEC-006), no `X-Device-Id` enforcement middleware, no full device-binding semantics for all attendance endpoints.
- **JWT dev key ephemeral:** if `Jwt:RsaPrivateKeyPem` not configured, RSA key is generated in memory; tokens invalid after restart. Configure persistent key before real environments.
- **RBAC/tenant integration tests:** TC-SEC-01 now covered for `GET /branches/{id}` (2026-12-28); still not covered for employees, org settings, or any other tenant-scoped resource once they exist.
- **Api.Tests:** no longer empty — has the `WebApplicationFactory`+SQLite harness and 4 branch tests (2026-12-28). Still no tests for auth (register/login/refresh/activate) or employees.
- **Vulnerable transitive packages:** warnings for `System.Security.Cryptography.Pkcs`, `System.Security.Cryptography.Xml`, `Newtonsoft.Json`, and (as of 2026-12-28, now that a working SDK surfaced the full warning set) `System.Text.Json` 11.0.0 and `Microsoft.Bcl.Cryptography` 10.0.2 (both high severity); remediate during hardening.
- **Mobile default template:** `apps/mobile/lib/main.dart` still Flutter counter app; SRS mobile features not started.
- **Invite/employee flows incomplete:** no invite regenerate, no employee list/detail/edit/deactivate; manager-branch scope checks still basic role check only.
- **No OpenAPI security scheme polish:** Swagger works but auth header/device header documentation not finalized.
- **No .NET/Flutter SDK baked into this sandbox image:** as of 2026-12-28 the sandbox had neither preinstalled, and `builds.dotnet.microsoft.com` (the official `dotnet-install.sh` target) is blocked by this environment's network egress policy. Worked around by installing `dotnet-sdk-10.0` via `packages.microsoft.com`'s apt feed (see §1). Flutter has no equivalent apt package; a future session touching mobile code will need another workaround (e.g. a direct, policy-allowed download) or environment configuration to add it.

## 6. Pending Tasks

### Immediate P1/M1
- [ ] Apply InitialCreate migration to local Postgres and smoke-test auth endpoints.
- [ ] Add integration tests (using the new `ApiWebApplicationFactory` SQLite harness) for register/login/refresh/activate.
- [ ] Extend TC-SEC-01-style RBAC/tenant tests to employees and any other tenant-scoped resource.
- [ ] Add rate limiting for login/activate/events (NFR-SEC-006).
- [ ] Enforce `X-Device-Id` for attendance-role protected endpoints.
- [ ] Add invite regenerate, employee list/get/edit/deactivate. (Branch edit/deactivate done 2026-12-28.)
- [ ] Add `/app/config`, `/me` contract alignment to SRS §10.2/10.3 as needed.
- [ ] Add audit log entity/service for auth/admin actions.
- [ ] Remediate transitive vulnerable-package warnings (`System.Text.Json`, `Microsoft.Bcl.Cryptography`, `System.Security.Cryptography.Pkcs/Xml`) — good next small task; no external infra needed, verify via `dotnet build` warning count before/after.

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
   `cd backend && dotnet ef database update --project src/PharmacyAttendance.Infrastructure --startup-project src/PharmacyAttendance.Api`
3. **Smoke test API:** run `dotnet run --project src/PharmacyAttendance.Api`, then test `POST /api/v1/auth/owner/register`, `POST /api/v1/auth/login`, `GET /api/v1/me`, `POST /api/v1/branches`, `POST /api/v1/employees`.
4. **Extend the integration test harness** (`backend/tests/PharmacyAttendance.Api.Tests/Infrastructure/ApiWebApplicationFactory.cs` + `TestDataFactory.cs`, added 2026-12-28) to cover register/login/refresh/activate and employee RBAC/tenant isolation, the same way `BranchesEndpointTests.cs` does for branches.
5. **Harden auth:** add rate limiting, `X-Device-Id` validation, persistent RSA key config, and Swagger security definitions.
6. **Continue P1 endpoints:** invite regenerate (`POST /employees/{id}/invite`), employee list/get/edit/deactivate per SRS §10.2. (Branch edit/deactivate done 2026-12-28.)
7. **After P1 stabilizes, start P2:** implement `attendance-engine` as pure C# domain service with §6 test vectors in `packages/geo_rules`.

## 8. Notes for Next Session

- Read `docs/SRS.md` selectively by milestone; do not reload entire file.
- Check `AGENTS.md` for commands/conventions and `development_progress.md` for current state.
- Current approved deviations/defaults: ASP.NET/Hangfire instead of NestJS/BullMQ; Android-first delivery priority; OI-1..14 defaults accepted unless user changes them.
- **Sandbox toolchain (as of 2026-12-28):** this sandbox had no .NET SDK preinstalled, and the official `dotnet-install.sh` script's download host (`builds.dotnet.microsoft.com`) is blocked by the network egress policy here — don't retry it. What worked: `curl -sSL -o /tmp/packages-microsoft-prod.deb https://packages.microsoft.com/config/ubuntu/24.04/packages-microsoft-prod.deb && dpkg -i /tmp/packages-microsoft-prod.deb && apt-get update && apt-get install -y dotnet-sdk-10.0` — resolves to .NET 10.0.116 at `/usr/bin/dotnet`, already on `PATH` (the `DOTNET_ROOT=/usr/local/share/dotnet` env var in `AGENTS.md`'s command examples is stale/unnecessary with this install path; AGENTS.md hasn't been changed since it's plausible other environments do have that path). This install is per-container and does not persist — expect to redo it each fresh session unless the environment image is updated to bake it in. Flutter has no apt-based equivalent; mobile work will need a different workaround.
- Integration testing against Postgres/Hangfire in a sandboxed session: `AddInfrastructure` (`backend/src/PharmacyAttendance.Infrastructure/DependencyInjection.cs`) now takes `enableHangfire`/`registerDbContext` flags, both forced off by `Program.cs` when `IWebHostEnvironment.EnvironmentName == "Testing"`. This is necessary, not just convenient: Hangfire's `UsePostgreSqlStorage` attempts schema installation synchronously and throws immediately without a reachable Postgres, and registering both Npgsql's and SQLite's EF Core provider services in the same `IServiceCollection` throws "only a single database provider can be registered" — so the Npgsql/Hangfire registrations have to be skipped at the source, not just overridden afterward in a test factory.
- There are uncommitted changes in the workspace; review `git status` before starting new work.
