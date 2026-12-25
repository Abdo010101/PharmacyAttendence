# Development Progress — Pharmacy Attendance

Last updated: 2026-12-25 (session end)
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

### P1/M1 — Manager-branch-scope fix on `EmployeeService.CreateAsync` (completed 2026-12-25)
- **Bug fixed:** FR-EMP-001 requires "The Owner (or a Manager, limited to their branches) adds an employee with ... assigned branches"; NFR-SEC-003 requires "Manager gets 403 outside their branches." `EmployeeService.CreateAsync` only validated that requested `branchIds` belonged to the caller's *organization*, not to the calling Manager's own assigned branches — a Manager could assign a new employee to any branch in the org, including ones they don't manage.
- **Fix:** when the caller's role is `Manager`, `CreateAsync` now additionally loads the manager's own `EmployeeBranch` assignments and returns `FORBIDDEN` (403) if any requested `branchId` isn't in that set. Owner callers are unaffected (no behavior change). Cross-org branch ids still return `NOT_FOUND` exactly as before (tenant isolation unchanged, that check runs first).
- Added `Microsoft.EntityFrameworkCore.InMemory` to `PharmacyAttendance.Api.Tests` (previously had no EF test provider and no tests at all) and 4 new tests in `Features/Employees/EmployeeServiceManagerScopeTests.cs` covering: manager assigns within scope (succeeds), manager assigns outside scope (403), manager assigns a mix of in/out-of-scope branches (403), owner assigns to any org branch (succeeds, regression check).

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
| Tests | Minimal | 2 domain tests pass; no API/integration tests |

## 4. Tests Executed and Their Results

Executed on 2026-12-25 from `backend/` (this session, on top of `main` — the dependency-vulnerability fix below is in open PR #3, not yet merged, so these warnings are still pre-existing on `main`):

| Command | Result |
|---|---|
| `dotnet build PharmacyAttendance.slnx` | **PASS** — 0 errors, 46 warnings (all pre-existing NU1902/NU1903 transitive-package advisories already fixed in unmerged PR #3; unrelated to this session's change) |
| `dotnet test PharmacyAttendance.slnx` | **PASS** — `PharmacyAttendance.Domain.Tests`: 2 passed, 0 failed, 0 skipped (unchanged). `PharmacyAttendance.Api.Tests`: 4 passed, 0 failed, 0 skipped (new — previously 0 tests existed in this project). |
| `flutter analyze/test` | **Not run** (no Flutter code touched this session) |

Previous session (2026-11-23) baseline, for reference:

| Command | Result |
|---|---|
| `dotnet build PharmacyAttendance.slnx` | PASS — 0 errors, warnings only (transitive vulnerable packages: System.Security.Cryptography.Pkcs/Xml, Newtonsoft.Json) |
| `dotnet test PharmacyAttendance.slnx` | PASS — `PharmacyAttendance.Domain.Tests`: 2 passed, 0 failed, 0 skipped. `PharmacyAttendance.Api.Tests`: no tests discovered. |

## 5. Known Bugs and Unresolved Issues

- **No DB applied/verified:** migration exists but was not applied to a live PostgreSQL instance.
- **Tenant filter caveat:** global query filter uses `ICurrentUser.OrganizationId`; services still must explicitly scope by org and handle unauthenticated/system contexts carefully.
- **Auth hardening incomplete:** no rate limiting (NFR-SEC-006), no `X-Device-Id` enforcement middleware, no full device-binding semantics for all attendance endpoints.
- **JWT dev key ephemeral:** if `Jwt:RsaPrivateKeyPem` not configured, RSA key is generated in memory; tokens invalid after restart. Configure persistent key before real environments.
- **No RBAC/tenant integration tests:** TC-SEC-01 not implemented.
- **Api.Tests empty:** no integration tests yet.
- **Vulnerable transitive packages:** warnings for `System.Security.Cryptography.Pkcs`, `System.Security.Cryptography.Xml`, `Newtonsoft.Json`; remediate during hardening.
- **Mobile default template:** `apps/mobile/lib/main.dart` still Flutter counter app; SRS mobile features not started.
- **Invite/employee flows incomplete:** no invite regenerate, no employee list/detail/edit/deactivate, no branch edit/deactivate (all implemented in open, unmerged PRs — see §8). ~~no manager-branch scope checks beyond basic role check~~ **`CreateAsync`'s manager-branch-scope check fixed 2026-12-25** (see §1); note that open PR #7 independently adds `UpdateAsync` with the *same* unfixed gap (org-level check only, no manager-scope check) — whoever merges #7 should port this session's fix into it too, or this PR should be rebased onto #7 once #7 merges.
- **No OpenAPI security scheme polish:** Swagger works but auth header/device header documentation not finalized.

## 6. Pending Tasks

### Immediate P1/M1
- [ ] Apply InitialCreate migration to local Postgres and smoke-test auth endpoints.
- [ ] Add integration tests (WebApplicationFactory + test DB) for register/login/refresh/activate/tenant isolation.
- [ ] Implement TC-SEC-01-style RBAC/tenant tests.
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
4. **Add integration test project setup:** use `WebApplicationFactory<Program>` + test Postgres/SQLite strategy; implement TC-SEC-01 (org A cannot access org B resource).
5. **Harden auth:** add rate limiting, `X-Device-Id` validation, persistent RSA key config, and Swagger security definitions.
6. **Continue P1 endpoints:** invite regenerate (`POST /employees/{id}/invite`), employee/branch CRUD per SRS §10.2.
7. **After P1 stabilizes, start P2:** implement `attendance-engine` as pure C# domain service with §6 test vectors in `packages/geo_rules`.

## 8. Notes for Next Session

- Read `docs/SRS.md` selectively by milestone; do not reload entire file.
- Check `AGENTS.md` for commands/conventions and `development_progress.md` for current state.
- Current approved deviations/defaults: ASP.NET/Hangfire instead of NestJS/BullMQ; Android-first delivery priority; OI-1..14 defaults accepted unless user changes them.
- There are uncommitted changes in the workspace; review `git status` before starting new work.
- **Run `gh api repos/Abdo010101/PharmacyAttendence/pulls?state=open` as an explicit, separate command *before* picking a task, every session, no exceptions.** This file lives on `main`, which has had exactly 1 commit (the initial bootstrap) for the project's entire history — every other piece of work below only exists on unmerged bot branches, so this section is stale the moment any of those merge or any new PR opens, and this instruction itself won't reach a future session unless this PR (or a later one carrying the same note) actually merges. This session made the mistake this note warns against: implemented and pushed a full dependency-vulnerability fix (identical to already-open PR #3) before checking open PRs, had to close the duplicate (PR #22) with an explanatory comment, and re-picked. Don't repeat that — check first.
- **Open PRs as of 2026-12-25** (none merged yet): #1/#2 (TC-SEC-01 RBAC/tenant tests — two overlapping approaches, need one picked and the other closed), #3 (dependency-vulnerability remediation — zero-risk, should merge first), #5 (login/activate rate limiting), #7 (employee/branch list/get/edit/deactivate — its new `UpdateAsync` has the same manager-branch-scope gap this session just fixed in `CreateAsync`, needs the same fix ported in), #9 (audit log), #11 (X-Device-Id enforcement), #13 (attendance engine core), #15 (Flutter mobile deps), #17 (OpenAPI/Swagger security), #19 (invite regenerate), #21 (`/me` contract alignment). This session added the manager-branch-scope fix on `EmployeeService.CreateAsync` (branch `bot/daily-2026-12-25-manager-branch-scope`), confirmed via the PR list and via grepping #7's actual diff that no open PR already fixes this specific gap.
- **Genuinely unclaimed small tasks** (not covered by any open PR as of 2026-12-25): weekly schedule (`PUT /employees/{id}/schedule`, FR-EMP-004); replacing the Flutter default template with a real clean-arch app shell (bigger, not "small"). Everything else in §6 below has an open PR.
- **The real blocker is review/merge bandwidth, not missing work:** 12 PRs have been opened against this repo, 0 merged, across roughly two weeks of daily sessions. Each session's highest-value action going forward may well be reviewing/merging the backlog (starting with #3, zero-risk) rather than opening a 13th.
- The sandboxed daily-session build environment does not ship the .NET SDK by default; `apt-get install -y dotnet-sdk-10.0` (Ubuntu noble has it in `noble-updates`) works and is fast (~1 min, no Microsoft CDN hosts needed). Confirm this each session until the environment image bakes it in.
