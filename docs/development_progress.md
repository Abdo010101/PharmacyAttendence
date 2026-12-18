# Development Progress — Pharmacy Attendance

Last updated: 2026-12-18 (session end)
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

### P1/M1 — RBAC/tenant isolation test coverage (2026-12-18, completed)
- Added `GET /api/v1/branches/{id}` (`IBranchService.GetByIdAsync`/`BranchService.GetByIdAsync`, `ManagerOrOwner` policy) so **TC-SEC-01** from `docs/SRS.md` §16/§17 ("owner A calls `GET /branches/{B1}`" for a branch in org B → 404) is literally exercisable; it relies on the existing EF Core tenant query filter (DI-3) plus an explicit `NOT_FOUND` mapping.
- Added `PharmacyAttendance.Api.Tests` RBAC/tenant-isolation test suite (NFR-SEC-003, DI-3, FR-EMP-001 AC2) backed by an EF Core SQLite **in-memory** provider (`Microsoft.EntityFrameworkCore.Sqlite`) — no live PostgreSQL needed:
  - `TestSupport/SqliteAppDbContextFactory.cs`, `TestSupport/FakeCurrentUser.cs` — reusable SQLite-backed `AppDbContext` + `ICurrentUser` test double.
  - `Security/BranchTenantIsolationTests.cs` — TC-SEC-01 (cross-org `GetByIdAsync` → `NOT_FOUND`/404), own-org `GetByIdAsync` success, and `ListAsync` tenant scoping (DI-3).
  - `Security/EmployeeTenantRbacTests.cs` — FR-EMP-001 AC2 (Manager inviting another Manager → `FORBIDDEN`), cross-org branch id on employee creation → `NOT_FOUND`, and the happy-path owner invite.
  - `Security/ControllerAuthorizationAttributeTests.cs` — reflection guard asserting `[Authorize(Policy=...)]` stays on `BranchesController`/`EmployeesController` actions (NFR-SEC-003 "every endpoint enforces RBAC").
- Installed `dotnet-sdk-10.0` via `apt-get` in this sandbox (no SDK was preinstalled); `DOTNET_ROOT` per `AGENTS.md` (`/usr/local/share/dotnet`) does not apply to this apt-installed SDK (`/usr/lib/dotnet`) — only relevant if this exact sandbox image is reused, not a code/behavior change.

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

### Backend (2026-12-18 session)
- `backend/src/PharmacyAttendance.Application/Common/Interfaces/IBranchService.cs` (added `GetByIdAsync`)
- `backend/src/PharmacyAttendance.Infrastructure/Services/BranchService.cs` (implemented `GetByIdAsync`, TC-SEC-01)
- `backend/src/PharmacyAttendance.Api/Controllers/BranchesController.cs` (added `GET /api/v1/branches/{id}`)
- `backend/tests/PharmacyAttendance.Api.Tests/PharmacyAttendance.Api.Tests.csproj` (added `Microsoft.EntityFrameworkCore.Sqlite`)
- `backend/tests/PharmacyAttendance.Api.Tests/TestSupport/FakeCurrentUser.cs`
- `backend/tests/PharmacyAttendance.Api.Tests/TestSupport/SqliteAppDbContextFactory.cs`
- `backend/tests/PharmacyAttendance.Api.Tests/Security/BranchTenantIsolationTests.cs`
- `backend/tests/PharmacyAttendance.Api.Tests/Security/EmployeeTenantRbacTests.cs`
- `backend/tests/PharmacyAttendance.Api.Tests/Security/ControllerAuthorizationAttributeTests.cs`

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
| Tenant/RBAC hardening | Partial | Global filter + basic policies; TC-SEC-01 and FR-EMP-001 AC2 covered by tests (2026-12-18) |
| Attendance engine (§6) | Not started | P2/M2 |
| Flutter feature implementation | Not started | Only scaffold/folder structure |
| Tests | Partial | 2 domain tests + 11 API/security (RBAC/tenant isolation) tests pass; no full HTTP-level (WebApplicationFactory) integration tests yet |

## 4. Tests Executed and Their Results

Executed on 2026-11-23 from `backend/`:

| Command | Result |
|---|---|
| `dotnet build PharmacyAttendance.slnx` | **PASS** — 0 errors, warnings only (transitive vulnerable packages: System.Security.Cryptography.Pkcs/Xml, Newtonsoft.Json) |
| `dotnet test PharmacyAttendance.slnx` | **PASS** — `PharmacyAttendance.Domain.Tests`: 2 passed, 0 failed, 0 skipped. `PharmacyAttendance.Api.Tests`: no tests discovered. |
| `flutter analyze/test` | **Not run** (mobile not implemented yet) |

Executed on 2026-12-18 from `backend/` (`dotnet-sdk-10.0` installed via apt for this session — no SDK was preinstalled):

| Command | Result |
|---|---|
| `dotnet build PharmacyAttendance.slnx` | **PASS** — 0 errors, warnings only (same pre-existing transitive vulnerable package warnings: `Microsoft.Bcl.Cryptography`, `System.Security.Cryptography.Pkcs`/`Xml`, `System.Text.Json`, plus a new `SQLitePCLRaw.lib.e_sqlite3` warning from the test-only SQLite package) |
| `dotnet test PharmacyAttendance.slnx` | **PASS** — `PharmacyAttendance.Domain.Tests`: 2 passed. `PharmacyAttendance.Api.Tests`: 11 passed, 0 failed, 0 skipped (RBAC/tenant isolation suite, SQLite in-memory provider). |
| `flutter analyze/test` | **Not run** (no Flutter code touched this session) |

## 5. Known Bugs and Unresolved Issues

- **No DB applied/verified:** migration exists but was not applied to a live PostgreSQL instance.
- **Tenant filter caveat:** global query filter uses `ICurrentUser.OrganizationId`; services still must explicitly scope by org and handle unauthenticated/system contexts carefully.
- **Auth hardening incomplete:** no rate limiting (NFR-SEC-006), no `X-Device-Id` enforcement middleware, no full device-binding semantics for all attendance endpoints.
- **JWT dev key ephemeral:** if `Jwt:RsaPrivateKeyPem` not configured, RSA key is generated in memory; tokens invalid after restart. Configure persistent key before real environments.
- **Api.Tests was empty; now has service-level RBAC/tenant tests (2026-12-18)**, but no full HTTP-level (`WebApplicationFactory`) integration tests yet — `AddInfrastructure` wires Hangfire.PostgreSql unconditionally, so a real `WebApplicationFactory<Program>` host needs either a live Postgres or a test-environment branch in `Program.cs`/`DependencyInjection.cs` to swap it out; deferred to a future session.
- **Manager branch-scope gap (discovered 2026-12-18):** FR-EMP-001 says a Manager adding an employee is "limited to their branches", but `EmployeeService.CreateAsync` only validates that branch ids belong to the caller's org, not that the calling Manager actually manages those specific branches (i.e. has an `EmployeeBranch` row with `IsManager = true` for each requested branch id). A Manager can currently assign a new employee to any branch in their org, not just the branches they manage. Not fixed this session (separate, slightly larger change); recommended as the next task.
- **Vulnerable transitive packages:** warnings for `System.Security.Cryptography.Pkcs`, `System.Security.Cryptography.Xml`, `Newtonsoft.Json`; remediate during hardening.
- **Mobile default template:** `apps/mobile/lib/main.dart` still Flutter counter app; SRS mobile features not started.
- **Invite/employee flows incomplete:** no invite regenerate, no employee list/detail/edit/deactivate, no branch edit/deactivate, no manager-branch scope checks beyond basic role check.
- **No OpenAPI security scheme polish:** Swagger works but auth header/device header documentation not finalized.

## 6. Pending Tasks

### Immediate P1/M1
- [ ] Apply InitialCreate migration to local Postgres and smoke-test auth endpoints.
- [ ] Add full HTTP-level integration tests (WebApplicationFactory + test DB) for register/login/refresh/activate — needs a test-environment DI branch so Hangfire.PostgreSql isn't wired against a live Postgres.
- [ ] Fix Manager branch-scope gap in `EmployeeService.CreateAsync` (FR-EMP-001: Manager must be limited to branches they manage, not their whole org) and add a regression test for it (manager gets 403 outside their branches, per NFR-SEC-003).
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
4. **Done (2026-12-18):** service-level RBAC/tenant-isolation tests (TC-SEC-01, FR-EMP-001 AC2) using a SQLite in-memory `AppDbContext`. Next: a full `WebApplicationFactory<Program>` HTTP-level suite — requires a test-environment DI branch so Hangfire.PostgreSql isn't wired against a live Postgres on host startup.
4b. **Fix the Manager branch-scope gap** found this session: `EmployeeService.CreateAsync` should reject branch ids the calling Manager doesn't manage (FR-EMP-001), not just ids outside the org.
5. **Harden auth:** add rate limiting, `X-Device-Id` validation, persistent RSA key config, and Swagger security definitions.
6. **Continue P1 endpoints:** invite regenerate (`POST /employees/{id}/invite`), employee/branch CRUD per SRS §10.2.
7. **After P1 stabilizes, start P2:** implement `attendance-engine` as pure C# domain service with §6 test vectors in `packages/geo_rules`.

## 8. Notes for Next Session

- Read `docs/SRS.md` selectively by milestone; do not reload entire file.
- Check `AGENTS.md` for commands/conventions and `development_progress.md` for current state.
- Current approved deviations/defaults: ASP.NET/Hangfire instead of NestJS/BullMQ; Android-first delivery priority; OI-1..14 defaults accepted unless user changes them.
- This sandbox had no .NET SDK preinstalled; it was installed via `apt-get install dotnet-sdk-10.0` (Ubuntu noble repos already carry 10.0.x). If a future session's sandbox also lacks `dotnet`, the same apt package works without needing `dot.net`/`builds.dotnet.microsoft.com` (that host is blocked by this environment's egress policy).
