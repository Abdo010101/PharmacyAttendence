# Development Progress — Pharmacy Attendance

Last updated: 2027-01-02 (session end)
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

### P1/M1 — TC-SEC-01 RBAC/tenant isolation integration tests (completed 2027-01-02)
- Added `GET /api/v1/branches/{id}` (ManagerOrOwner, FR-BRN-003) to complete the branch read path needed to reproduce the literal TC-SEC-01 scenario ("owner A calls GET /branches/{B1 of org B} → 404").
- Split `Infrastructure.DependencyInjection.AddInfrastructure` into a shared `AddApplicationServices` core plus a new `AddInfrastructureForTesting` that skips Npgsql/Hangfire (both require a live PostgreSQL instance not available in this sandbox). `Program.cs` now branches on `IsEnvironment("Testing")` so production wiring is unchanged and tests get a lightweight host.
- Added `PharmacyAttendance.Api.Tests/CustomWebApplicationFactory.cs`: boots the real `Program` host in the `Testing` environment with a SQLite in-memory `AppDbContext` (schema created via `EnsureCreated`), so integration tests run with zero external infrastructure.
- Added `PharmacyAttendance.Api.Tests/TenantRbacIsolationTests.cs` (6 tests, NFR-SEC-003 / TC-SEC-01):
  - `TC_SEC_01_OwnerA_GetBranch_OfOrgB_Returns404` — literal SRS §16 TC-SEC-01 scenario.
  - `NFR_SEC_003_OrgB_BranchList_NeverContainsOrgABranches` — tenant filter on list endpoint.
  - `NFR_SEC_003_OrgB_ResetDevice_OnOrgAEmployee_Returns404` — cross-tenant write path also 404s.
  - `RBAC_Employee_CannotCreateBranch_Returns403` — Employee role blocked by `OwnerOnly`/`ManagerOrOwner` policies on branch create/list and employee create.
  - `RBAC_Manager_CannotInviteAnotherManager_Returns403` — existing business rule (Manager inviting Manager) now covered end-to-end.
  - `Unauthenticated_Request_Returns401` — no token → 401.
- Added `Microsoft.AspNetCore.Mvc.Testing` and `Microsoft.EntityFrameworkCore.Sqlite` to `PharmacyAttendance.Api.Tests.csproj`.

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
- 2027-01-02: `backend/src/PharmacyAttendance.Application/Common/Interfaces/IBranchService.cs` (added `GetByIdAsync`), `backend/src/PharmacyAttendance.Infrastructure/Services/BranchService.cs` (implemented `GetByIdAsync`), `backend/src/PharmacyAttendance.Api/Controllers/BranchesController.cs` (added `GET {id}`), `backend/src/PharmacyAttendance.Infrastructure/DependencyInjection.cs` (split `AddApplicationServices`/`AddInfrastructureForTesting`), `backend/src/PharmacyAttendance.Api/Program.cs` (Testing environment branch), `backend/tests/PharmacyAttendance.Api.Tests/PharmacyAttendance.Api.Tests.csproj`, `backend/tests/PharmacyAttendance.Api.Tests/CustomWebApplicationFactory.cs` (new), `backend/tests/PharmacyAttendance.Api.Tests/TenantRbacIsolationTests.cs` (new)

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
| Tenant/RBAC hardening | Partial | Global filter + basic policies; TC-SEC-01/NFR-SEC-003 integration tests now cover branches/employees endpoints (see below) |
| Attendance engine (§6) | Not started | P2/M2 |
| Flutter feature implementation | Not started | Only scaffold/folder structure |
| Tests | Growing | 2 domain tests + 6 API integration tests (TC-SEC-01/RBAC), all passing |

## 4. Tests Executed and Their Results

Executed on 2026-11-23 from `backend/`:

| Command | Result |
|---|---|
| `dotnet build PharmacyAttendance.slnx` | **PASS** — 0 errors, warnings only (transitive vulnerable packages: System.Security.Cryptography.Pkcs/Xml, Newtonsoft.Json) |
| `dotnet test PharmacyAttendance.slnx` | **PASS** — `PharmacyAttendance.Domain.Tests`: 2 passed, 0 failed, 0 skipped. `PharmacyAttendance.Api.Tests`: no tests discovered. |
| `flutter analyze/test` | **Not run** (mobile not implemented yet) |

Executed on 2027-01-02 from `backend/` (`.NET 10 SDK 10.0.116` installed via `apt-get install dotnet-sdk-10.0`, no local SDK was present at session start):

| Command | Result |
|---|---|
| `dotnet build PharmacyAttendance.slnx` | **PASS** — 0 errors, 46 warnings (same pre-existing transitive vulnerable-package warnings, unchanged by this session) |
| `dotnet test PharmacyAttendance.slnx` | **PASS** — `PharmacyAttendance.Domain.Tests`: 2 passed. `PharmacyAttendance.Api.Tests`: 6 passed, 0 failed, 0 skipped (new TC-SEC-01/NFR-SEC-003 RBAC+tenant-isolation suite, run against SQLite in-memory via `WebApplicationFactory`, no external infra) |
| `flutter analyze` / `flutter test` | Not run — no Flutter code touched this session |

## 5. Known Bugs and Unresolved Issues

- **No DB applied/verified:** migration exists but was not applied to a live PostgreSQL instance.
- **Tenant filter caveat:** global query filter uses `ICurrentUser.OrganizationId`; services still must explicitly scope by org and handle unauthenticated/system contexts carefully.
- **Auth hardening incomplete:** no rate limiting (NFR-SEC-006), no `X-Device-Id` enforcement middleware, no full device-binding semantics for all attendance endpoints.
- **JWT dev key ephemeral:** if `Jwt:RsaPrivateKeyPem` not configured, RSA key is generated in memory; tokens invalid after restart. Configure persistent key before real environments.
- ~~**No RBAC/tenant integration tests:** TC-SEC-01 not implemented.~~ Fixed 2027-01-02: see `TenantRbacIsolationTests.cs`. Coverage is still partial — only branches/employees endpoints are exercised; add equivalent coverage once attendance (P2) endpoints exist.
- ~~**Api.Tests empty:** no integration tests yet.~~ Fixed 2027-01-02: 6 integration tests now run via `CustomWebApplicationFactory` (SQLite in-memory).
- **Vulnerable transitive packages:** warnings for `System.Security.Cryptography.Pkcs`, `System.Security.Cryptography.Xml`, `Newtonsoft.Json`; remediate during hardening. (Still open — not touched this session to keep the change focused; also note `Microsoft.EntityFrameworkCore.Sqlite`'s `SQLitePCLRaw.lib.e_sqlite3` transitive dependency now adds one more NU1903 warning, test-project-only.)
- **No local .NET SDK in a fresh sandbox:** this session's container had no `dotnet` at all (`AGENTS.md`'s `DOTNET_ROOT=/usr/local/share/dotnet` assumed one). Installed via `apt-get install dotnet-sdk-10.0` (Ubuntu 24.04 noble-updates has it) since `dot.net`/`builds.dotnet.microsoft.com` installer script is blocked by this sandbox's network egress policy. Future sessions: check `dotnet --version` early; use apt if missing.
- **Mobile default template:** `apps/mobile/lib/main.dart` still Flutter counter app; SRS mobile features not started.
- **Invite/employee flows incomplete:** no invite regenerate, no employee list/detail/edit/deactivate, no branch edit/deactivate, no manager-branch scope checks beyond basic role check.
- **No OpenAPI security scheme polish:** Swagger works but auth header/device header documentation not finalized.

## 6. Pending Tasks

### Immediate P1/M1
- [ ] Apply InitialCreate migration to local Postgres and smoke-test auth endpoints.
- [ ] Extend integration tests (same `CustomWebApplicationFactory` pattern) to cover register/login/refresh/activate flows directly (currently only exercised indirectly as setup for the RBAC/tenant tests).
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
4. ~~**Add integration test project setup:** use `WebApplicationFactory<Program>` + test Postgres/SQLite strategy; implement TC-SEC-01 (org A cannot access org B resource).~~ Done 2027-01-02 — reuse `CustomWebApplicationFactory` for new test classes (e.g. auth flows, once attendance endpoints exist).
5. **Harden auth:** add rate limiting, `X-Device-Id` validation, persistent RSA key config, and Swagger security definitions.
6. **Continue P1 endpoints:** invite regenerate (`POST /employees/{id}/invite`), employee/branch CRUD per SRS §10.2.
7. **After P1 stabilizes, start P2:** implement `attendance-engine` as pure C# domain service with §6 test vectors in `packages/geo_rules`.

## 8. Notes for Next Session

- Read `docs/SRS.md` selectively by milestone; do not reload entire file.
- Check `AGENTS.md` for commands/conventions and `development_progress.md` for current state.
- Current approved deviations/defaults: ASP.NET/Hangfire instead of NestJS/BullMQ; Android-first delivery priority; OI-1..14 defaults accepted unless user changes them.
- There are uncommitted changes in the workspace; review `git status` before starting new work.
