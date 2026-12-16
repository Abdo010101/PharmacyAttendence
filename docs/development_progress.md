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

### P1/M1 — Employee & Branch CRUD Completion (completed 2026-12-16)
- Implemented the remaining FR-EMP-002/FR-EMP-003 and FR-BRN-002 endpoints per SRS §10.2:
  - `GET /api/v1/employees` (ManagerOrOwner) — list, filterable by `branchId`/`status`, searchable by
    name (FR-EMP-003). Manager calls are scoped to employees sharing at least one branch with the
    manager; "current state" (inside/outside/absent) is **not** filterable yet since it needs the
    attendance engine (§6, P2, not started).
  - `GET /api/v1/employees/{id}` (ManagerOrOwner) — detail, same manager scoping (FR-EMP-002).
  - `PATCH /api/v1/employees/{id}` (ManagerOrOwner) — edit full name, mobile, job title, role and
    branch/managed-branch assignments; a Manager still cannot promote to/edit a `Manager` role
    (FR-EMP-002).
  - `POST /api/v1/employees/{id}/deactivate` (OwnerOnly) — sets `Status = Inactive`, revokes all
    active refresh tokens, unbinds the active device (FR-EMP-002). Force-closing an open attendance
    session (close reason `DEACTIVATED`) is **not** implemented — there is no session entity yet.
  - `PATCH /api/v1/branches/{id}` (OwnerOnly) — edit name/address/location/radius, same validation
    as create (FR-BRN-002).
  - `POST /api/v1/branches/{id}/deactivate` (OwnerOnly) — sets `Status = Inactive` (FR-BRN-002).
    `GET /branches/{id}` was intentionally **not** added here — it's already implemented in the
    open, unmerged PR #2 (see below); adding it again would conflict.
- Added `IBranchService.UpdateAsync/DeactivateAsync`, `IEmployeeService.ListAsync/GetByIdAsync/
  UpdateAsync/DeactivateAsync` and their `BranchService`/`EmployeeService` implementations.
- Added 12 new tests (`Features/Branches/BranchServiceCrudTests.cs`,
  `Features/Employees/EmployeeServiceCrudTests.cs`) using the EF Core InMemory provider — no live
  PostgreSQL required. Covers: field updates, validation errors, not-found, deactivate side effects
  (status/device/tokens), manager branch-scoping on list/get, and manager-cannot-touch-Manager-role
  on update.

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

### Backend (key files, this session — 2026-12-16)
- `backend/src/PharmacyAttendance.Application/Common/Interfaces/IBranchService.cs` (added `UpdateAsync`, `DeactivateAsync`)
- `backend/src/PharmacyAttendance.Application/Common/Interfaces/IEmployeeService.cs` (added `ListAsync`, `GetByIdAsync`, `UpdateAsync`, `DeactivateAsync`)
- `backend/src/PharmacyAttendance.Application/Features/Employees/EmployeeContracts.cs` (added `UpdateEmployeeRequest`, `EmployeeListQuery`)
- `backend/src/PharmacyAttendance.Infrastructure/Services/BranchService.cs` (added `UpdateAsync`, `DeactivateAsync`)
- `backend/src/PharmacyAttendance.Infrastructure/Services/EmployeeService.cs` (added `ListAsync`, `GetByIdAsync`, `UpdateAsync`, `DeactivateAsync`, manager branch-scoping helper)
- `backend/src/PharmacyAttendance.Api/Controllers/BranchesController.cs` (added `PATCH /{id}`, `POST /{id}/deactivate`)
- `backend/src/PharmacyAttendance.Api/Controllers/EmployeesController.cs` (added `GET`, `GET /{id}`, `PATCH /{id}`, `POST /{id}/deactivate`)
- `backend/tests/PharmacyAttendance.Api.Tests/Features/TestSupport/FakeCurrentUser.cs`, `FakeDateTimeProvider.cs`, `TestDbContextFactory.cs`
- `backend/tests/PharmacyAttendance.Api.Tests/Features/Branches/BranchServiceCrudTests.cs`
- `backend/tests/PharmacyAttendance.Api.Tests/Features/Employees/EmployeeServiceCrudTests.cs`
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
| Branch/employee basics | Partial | Create/list/edit/deactivate branch; create/list/get/edit/deactivate/reset-device employee implemented. Invite regenerate, weekly schedule still pending. |
| EF migration | Created, not applied | InitialCreate generated; no local DB verified in this session |
| Tenant/RBAC hardening | Partial | Global filter + basic policies; TC-SEC-01 tests exist in open, unmerged PRs #1/#2 (not merged as of this session) |
| Attendance engine (§6) | Not started | P2/M2 |
| Flutter feature implementation | Not started | Only scaffold/folder structure |
| Tests | Partial | 2 domain tests + 12 new employee/branch CRUD tests (this session) pass; PRs #1/#2 separately add TC-SEC-01 tests, PR #5 adds rate-limit tests — none merged yet, so `main` itself only has 14 tests until those land. |

## 4. Tests Executed and Their Results

Executed on 2026-11-23 from `backend/`:

| Command | Result |
|---|---|
| `dotnet build PharmacyAttendance.slnx` | **PASS** — 0 errors, warnings only (transitive vulnerable packages: System.Security.Cryptography.Pkcs/Xml, Newtonsoft.Json) |
| `dotnet test PharmacyAttendance.slnx` | **PASS** — `PharmacyAttendance.Domain.Tests`: 2 passed, 0 failed, 0 skipped. `PharmacyAttendance.Api.Tests`: no tests discovered. |
| `flutter analyze/test` | **Not run** (mobile not implemented yet) |

Executed on 2026-12-16 from `backend/` (bot session; .NET 10 SDK installed via `apt-get install -y dotnet-sdk-10.0`, since it is not preinstalled in this sandbox and Microsoft's own installer CDN hosts are blocked by this session's network policy):

| Command | Result |
|---|---|
| `dotnet build PharmacyAttendance.slnx` | **PASS** — 0 errors, 0 CS warnings. NuGet NU1902/NU1903 advisories remain (transitive packages); PR #3 (open, unmerged) already remediates these. |
| `dotnet test PharmacyAttendance.slnx` | **PASS** — `PharmacyAttendance.Domain.Tests`: 2 passed. `PharmacyAttendance.Api.Tests`: 12 passed, 0 failed, 0 skipped (new `Features/Branches/BranchServiceCrudTests` + `Features/Employees/EmployeeServiceCrudTests`). |
| `flutter analyze/test` | **Not run** (no Flutter code touched; Flutter SDK not available in this sandbox) |

## 5. Known Bugs and Unresolved Issues

- **No DB applied/verified:** migration exists but was not applied to a live PostgreSQL instance.
- **Tenant filter caveat:** global query filter uses `ICurrentUser.OrganizationId`; services still must explicitly scope by org and handle unauthenticated/system contexts carefully.
- **Auth hardening incomplete:** no rate limiting (NFR-SEC-006), no `X-Device-Id` enforcement middleware, no full device-binding semantics for all attendance endpoints.
- **JWT dev key ephemeral:** if `Jwt:RsaPrivateKeyPem` not configured, RSA key is generated in memory; tokens invalid after restart. Configure persistent key before real environments.
- **No RBAC/tenant integration tests on `main` yet:** TC-SEC-01 is implemented in two open, unmerged PRs (#1, #2 — see below); neither is merged as of this session.
- **Api.Tests was empty; now has initial coverage** (12 tests, `Features/Branches` + `Features/Employees`, this session).
- **Vulnerable transitive packages:** warnings for `System.Security.Cryptography.Pkcs`/`.Xml`, `Microsoft.Bcl.Cryptography`, `System.Text.Json`; already remediated in open, unmerged PR #3.
- **Mobile default template:** `apps/mobile/lib/main.dart` still Flutter counter app; SRS mobile features not started.
- **Invite/employee flows partially complete:** employee list/get/edit/deactivate and branch edit/deactivate added this session; invite regenerate (`POST /employees/{id}/invite`) and weekly schedule (`PUT /employees/{id}/schedule`, FR-EMP-004) still pending. Manager-branch scope checks now exist for employee list/get/edit (new `IsAccessibleToCallerAsync` helper in `EmployeeService`), but `EmployeeService.CreateAsync` still does not verify a Manager's requested `BranchIds` are within their own assigned branches — tracked as a remaining gap.
- **No OpenAPI security scheme polish:** Swagger works but auth header/device header documentation not finalized.
- **Open, unmerged bot PRs as of 2026-12-16** (check `gh api repos/Abdo010101/PharmacyAttendence/pulls?state=open` before picking a task — this session initially skipped that check, duplicated #1/#2's TC-SEC-01 work, and had to close its own PR #6 as a result):
  - #1 — TC-SEC-01 RBAC/tenant integration tests (`WebApplicationFactory` + SQLite)
  - #2 — TC-SEC-01 tenant-isolation tests (service-level SQLite) + `GET /branches/{id}`
  - #3 — remediate vulnerable transitive NuGet packages
  - #5 — login/activate rate limiting (NFR-SEC-006)
  - Recommend merging #3 first (zero-risk), resolving the #1/#2 overlap, then #5, before starting new work that touches the same files.

## 6. Pending Tasks

### Immediate P1/M1
- [ ] Apply InitialCreate migration to local Postgres and smoke-test auth endpoints.
- [ ] Add integration tests (WebApplicationFactory + test DB) for register/login/refresh/activate/tenant isolation. (TC-SEC-01 itself: see open PRs #1/#2.)
- [x] ~~Implement TC-SEC-01-style RBAC/tenant tests.~~ Done in open, unmerged PRs #1 and #2 — merge one of those, don't re-implement.
- [ ] Add rate limiting for login/activate/events (NFR-SEC-006). (See open PR #5.)
- [ ] Enforce `X-Device-Id` for attendance-role protected endpoints. (No attendance endpoints exist yet to protect — P2/M2 — but the middleware itself is self-contained and could be built ahead of them.)
- [x] Add employee list/get/edit/deactivate, branch edit/deactivate. (This session, 2026-12-16; `GET /branches/{id}` deliberately left to open PR #2.)
- [ ] Add invite regenerate (`POST /employees/{id}/invite`) and weekly schedule (`PUT /employees/{id}/schedule`, FR-EMP-004).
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
4. **Add integration test project setup:** use `WebApplicationFactory<Program>` + test Postgres/SQLite strategy; implement TC-SEC-01 (org A cannot access org B resource).
5. **Harden auth:** add rate limiting, `X-Device-Id` validation, persistent RSA key config, and Swagger security definitions.
6. **Continue P1 endpoints:** invite regenerate (`POST /employees/{id}/invite`), employee/branch CRUD per SRS §10.2.
7. **After P1 stabilizes, start P2:** implement `attendance-engine` as pure C# domain service with §6 test vectors in `packages/geo_rules`.

## 8. Notes for Next Session

- Read `docs/SRS.md` selectively by milestone; do not reload entire file.
- Check `AGENTS.md` for commands/conventions and `development_progress.md` for current state.
- Current approved deviations/defaults: ASP.NET/Hangfire instead of NestJS/BullMQ; Android-first delivery priority; OI-1..14 defaults accepted unless user changes them.
- There are uncommitted changes in the workspace; review `git status` before starting new work.
- **Always run `gh api repos/Abdo010101/PharmacyAttendence/pulls?state=open` before picking a task**, not after implementing it. This session skipped that check, duplicated TC-SEC-01 work already open in PRs #1/#2, and had to close its own PR (#6) once it read this file's §5 list (which already named #1/#2/#3) and the Notion status page. See §5 for the current open-PR list.
- **2026-12-16:** this sandbox had no .NET SDK preinstalled. `apt-get install -y dotnet-sdk-10.0` works (Ubuntu 24.04 ships .NET via its own apt feed) — the official `dot.net`/`builds.dotnet.microsoft.com` installer script is blocked by this session's network policy. Flutter SDK was not available either; no mobile work was attempted.
- Recommended next tasks, in order: merge PR #3 (dependency fix, zero-risk) → resolve the #1/#2 TC-SEC-01 overlap → merge PR #5 (rate limiting) → then genuinely new ground: invite regenerate / weekly schedule (FR-EMP-004), `X-Device-Id` enforcement middleware, or starting the P2 attendance engine (§6, TC-CALC-01..07).
