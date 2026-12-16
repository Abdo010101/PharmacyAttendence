# Development Progress — Pharmacy Attendance

Last updated: 2026-12-16 (session end)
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

### P1/M1 — Tenant Isolation / RBAC Tests (completed 2026-12-16)
- Implemented TC-SEC-01-style automated tests (NFR-SEC-003, DI-3) covering tenant isolation and
  role-based authorization at the `BranchService`/`EmployeeService`/`AppDbContext` layer, using the
  EF Core InMemory provider so no live PostgreSQL instance is required:
  - Org A only ever sees Org A branches (`BranchService.ListAsync`), verified both through the
    service and through a direct `AppDbContext` query that relies solely on the `ITenantEntity`
    global query filter.
  - Org A cannot reset a device belonging to an Org B employee (`EmployeeService.ResetDeviceAsync`
    returns `NOT_FOUND`, not a leak); same-org reset still succeeds.
  - Org A cannot invite an employee into an Org B branch (`EmployeeService.CreateAsync` returns
    `NOT_FOUND` for a cross-tenant branch id).
  - A Manager cannot create another Manager (`FORBIDDEN`), while an Owner can (control case).
- Added `tests/PharmacyAttendance.Api.Tests/Security/TenantIsolationTests.cs` plus
  `TestSupport/FakeCurrentUser.cs`, `TestSupport/FakeDateTimeProvider.cs`,
  `TestSupport/TestDbContextFactory.cs`.
- Added `Microsoft.EntityFrameworkCore.InMemory` package reference to
  `PharmacyAttendance.Api.Tests.csproj`.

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

### Backend (key files, this session)
- `backend/tests/PharmacyAttendance.Api.Tests/Security/TenantIsolationTests.cs`
- `backend/tests/PharmacyAttendance.Api.Tests/Security/TestSupport/FakeCurrentUser.cs`
- `backend/tests/PharmacyAttendance.Api.Tests/Security/TestSupport/FakeDateTimeProvider.cs`
- `backend/tests/PharmacyAttendance.Api.Tests/Security/TestSupport/TestDbContextFactory.cs`
- `backend/tests/PharmacyAttendance.Api.Tests/PharmacyAttendance.Api.Tests.csproj` (added EF Core InMemory package)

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
| Tenant/RBAC hardening | Partial | Global filter + basic policies; TC-SEC-01 tenant-isolation/RBAC tests added (service-layer, EF InMemory) |
| Attendance engine (§6) | Not started | P2/M2 |
| Flutter feature implementation | Not started | Only scaffold/folder structure |
| Tests | Partial | 2 domain tests + 7 TC-SEC-01 tenant/RBAC tests pass; no full HTTP integration tests yet |

## 4. Tests Executed and Their Results

Executed on 2026-11-23 from `backend/`:

| Command | Result |
|---|---|
| `dotnet build PharmacyAttendance.slnx` | **PASS** — 0 errors, warnings only (transitive vulnerable packages: System.Security.Cryptography.Pkcs/Xml, Newtonsoft.Json) |
| `dotnet test PharmacyAttendance.slnx` | **PASS** — `PharmacyAttendance.Domain.Tests`: 2 passed, 0 failed, 0 skipped. `PharmacyAttendance.Api.Tests`: no tests discovered. |
| `flutter analyze/test` | **Not run** (mobile not implemented yet) |

Executed on 2026-12-16 from `backend/` (bot session; .NET 10 SDK installed via `apt-get install dotnet-sdk-10.0` since it was not preinstalled in the sandbox):

| Command | Result |
|---|---|
| `dotnet build PharmacyAttendance.slnx` | **PASS** — 0 errors, 0 CS warnings. NuGet NU1902/NU1903 advisories remain (transitive `System.Security.Cryptography.Pkcs`/`.Xml`, `System.Text.Json`, `Microsoft.Bcl.Cryptography`); not remediated this session. |
| `dotnet test PharmacyAttendance.slnx` | **PASS** — `PharmacyAttendance.Domain.Tests`: 2 passed. `PharmacyAttendance.Api.Tests`: 7 passed, 0 failed, 0 skipped (new `TenantIsolationTests`, TC-SEC-01). |
| `flutter analyze/test` | **Not run** (no Flutter code touched this session; Flutter SDK not available in this sandbox) |

## 5. Known Bugs and Unresolved Issues

- **No DB applied/verified:** migration exists but was not applied to a live PostgreSQL instance.
- **Tenant filter caveat:** global query filter uses `ICurrentUser.OrganizationId`; services still must explicitly scope by org and handle unauthenticated/system contexts carefully.
- **Auth hardening incomplete:** no rate limiting (NFR-SEC-006), no `X-Device-Id` enforcement middleware, no full device-binding semantics for all attendance endpoints.
- **JWT dev key ephemeral:** if `Jwt:RsaPrivateKeyPem` not configured, RSA key is generated in memory; tokens invalid after restart. Configure persistent key before real environments.
- **RBAC/tenant tests are service-layer, not full HTTP integration:** TC-SEC-01 is now covered via
  `BranchService`/`EmployeeService`/`AppDbContext` directly against an EF Core InMemory database;
  no `WebApplicationFactory` HTTP-level integration tests exist yet (would also need to stub out
  Hangfire's `UsePostgreSqlStorage`/`AddHangfireServer`, which assume a live Postgres connection
  at host startup).
- **Api.Tests was empty; now has initial coverage** (`Security/TenantIsolationTests.cs`, 7 tests).
- **Vulnerable transitive packages:** warnings for `System.Security.Cryptography.Pkcs`, `System.Security.Cryptography.Xml`, `Newtonsoft.Json`; remediate during hardening.
- **Mobile default template:** `apps/mobile/lib/main.dart` still Flutter counter app; SRS mobile features not started.
- **Invite/employee flows incomplete:** no invite regenerate, no employee list/detail/edit/deactivate, no branch edit/deactivate, no manager-branch scope checks beyond basic role check.
- **No OpenAPI security scheme polish:** Swagger works but auth header/device header documentation not finalized.

## 6. Pending Tasks

### Immediate P1/M1
- [ ] Apply InitialCreate migration to local Postgres and smoke-test auth endpoints.
- [ ] Add full HTTP integration tests (WebApplicationFactory + test DB) for register/login/refresh/activate; service-layer TC-SEC-01 tenant/RBAC tests are done (see Completed, 2026-12-16), but these would need Hangfire's Postgres-backed storage/server stubbed out for the host to boot without a live DB.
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
4. **Add integration test project setup:** use `WebApplicationFactory<Program>` + test Postgres/SQLite strategy for full HTTP-level tests; TC-SEC-01 (org A cannot access org B resource) is already covered at the service layer (see `Security/TenantIsolationTests.cs`).
5. **Harden auth:** add rate limiting, `X-Device-Id` validation, persistent RSA key config, and Swagger security definitions.
6. **Continue P1 endpoints:** invite regenerate (`POST /employees/{id}/invite`), employee/branch CRUD per SRS §10.2.
7. **After P1 stabilizes, start P2:** implement `attendance-engine` as pure C# domain service with §6 test vectors in `packages/geo_rules`.

## 8. Notes for Next Session

- Read `docs/SRS.md` selectively by milestone; do not reload entire file.
- Check `AGENTS.md` for commands/conventions and `development_progress.md` for current state.
- Current approved deviations/defaults: ASP.NET/Hangfire instead of NestJS/BullMQ; Android-first delivery priority; OI-1..14 defaults accepted unless user changes them.
- There are uncommitted changes in the workspace; review `git status` before starting new work.
- **2026-12-16:** the sandbox used for this session had no .NET SDK preinstalled; it was installed via `apt-get install -y dotnet-sdk-10.0` (works offline-friendly through the apt mirrors available to this session — the `dot.net`/`builds.dotnet.microsoft.com` installer script is blocked by this session's network policy). Flutter SDK was not available and still isn't; no mobile work was attempted. Next session should check for `dotnet`/`flutter` on `$PATH` first and install via apt if missing before assuming the task needs to be skipped.
- Recommended next task: full `WebApplicationFactory`-based HTTP integration tests for auth endpoints (register/login/refresh/activate), which requires temporarily swapping out Hangfire's Postgres storage/server for an in-memory/no-op stand-in during tests — or add the `X-Device-Id` enforcement middleware (SRS NFR-SEC-005 area), which is pure in-process ASP.NET middleware work with no external services needed.
