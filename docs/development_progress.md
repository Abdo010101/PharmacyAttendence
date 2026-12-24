# Development Progress — Pharmacy Attendance

Last updated: 2026-12-24 (session end)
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

### P1/M1 — `/me` contract alignment to SRS §10.2 (2026-12-24, completed)
- `GET /api/v1/me` (FR-GEN-002) now returns the full "Profile, roles, branches, settings snapshot" contract: added `branches` (the caller's `EmployeeBranch` assignments — empty for Owner, who manages branches via `GET /branches` instead) and `settings` (the full `OrganizationSettings` `[CONFIG]` snapshot: geofence/accuracy, exit/auto-checkout, session, notification and retention settings) alongside the existing profile fields.
- `GET /api/v1/app/config` (FR-GEN-003) reviewed against SRS §10.2 — already returns `minSupportedVersion`/`consentVersion` from `[CONFIG]`, no change needed.
- Installed .NET 10 SDK in the sandboxed session (`apt-get install dotnet-sdk-10.0`, Ubuntu `noble` repo) since no SDK was preinstalled.
- Added `MeControllerTests` (service-level: `MeController` exercised directly against a real `AppDbContext` over an in-memory SQLite connection, no ASP.NET Core host, no Hangfire, no live Postgres) — 2 new tests.
- Result: `dotnet test PharmacyAttendance.slnx` passes — Domain.Tests 2/2, Api.Tests 2/2.
- **Note:** a first attempt this session picked TC-SEC-01 RBAC/tenant-isolation tests and fully implemented/pushed it (PR #20) before checking the open PR list; it turned out to duplicate already-open PRs #1 and #2. Closed #20 with an explanatory comment and re-picked this task after checking `gh api repos/Abdo010101/PharmacyAttendence/pulls?state=open` — see the bolded process note in §8, which every session from 2026-12-15 onward has had to re-discover because this fix has never reached a merged `main`.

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
- `backend/src/PharmacyAttendance.Api/Controllers/MeController.cs` (added `branches`/`settings` to the `/me` response)
- `backend/tests/PharmacyAttendance.Api.Tests/Features/MeControllerTests.cs`
- `backend/tests/PharmacyAttendance.Api.Tests/PharmacyAttendance.Api.Tests.csproj` (added `Microsoft.EntityFrameworkCore.Sqlite`)

### Mobile
- `apps/mobile/` Flutter scaffold created (`flutter create --org com.pharmacy --project-name pharmacy_attendance --platforms android,ios mobile`)
- Clean-arch folders created: `apps/mobile/lib/{core,data,domain,features,l10n}` and `apps/mobile/test/{core,features}`
- `apps/mobile/lib/main.dart` still default Flutter template.

## 3. Current Implementation Status

| Area | Status | Notes |
|---|---|---|
| Repo bootstrap | Done | Monorepo, SRS, README, AGENTS, progress file present |
| Backend clean-arch skeleton | Done | Builds with 0 errors |
| P1 auth/org foundation | Partial | Register/login/refresh/activate/logout implemented; `/me` now returns branches+settings snapshot (FR-GEN-002), `/app/config` unchanged |
| Branch/employee basics | Partial | Create/list branch, create employee+invite, reset device implemented |
| EF migration | Created, not applied | InitialCreate generated; no local DB verified in this session |
| Tenant/RBAC hardening | Partial | Global filter + basic policies; TC-SEC-01 tests exist as open, unmerged PRs #1/#2 (not yet on `main`) |
| Attendance engine (§6) | Not started on `main` | Pure engine exists as open, unmerged PR #13 |
| Flutter feature implementation | Not started on `main` | Dependencies added in open, unmerged PR #15; default template otherwise |
| Tests | Minimal on `main` | 2 domain + 2 `/me` API tests pass on `main`; see **12 open, unmerged PRs** note in §5/§8 for everything else already implemented but not yet merged |

## 4. Tests Executed and Their Results

Executed on 2026-12-24 from `backend/` (.NET 10 SDK installed via `apt-get install dotnet-sdk-10.0`, no live Postgres used):

| Command | Result |
|---|---|
| `dotnet build PharmacyAttendance.slnx` | **PASS** — 0 errors, warnings only (transitive vulnerable packages: System.Security.Cryptography.Pkcs/Xml, Microsoft.Bcl.Cryptography, System.Text.Json — fix already open, unmerged as PR #3) |
| `dotnet test PharmacyAttendance.slnx` | **PASS** — `PharmacyAttendance.Domain.Tests`: 2 passed. `PharmacyAttendance.Api.Tests`: 2 passed (new `MeControllerTests`). 0 failed, 0 skipped. |
| `flutter analyze/test` | **Not run** (no Flutter code touched this session) |

Previously executed on 2026-11-23 — same build result; `PharmacyAttendance.Api.Tests` had no tests discovered at that time.

## 5. Known Bugs and Unresolved Issues

- **🔴 12 open PRs against `main`, 0 merged, growing daily since 2026-12-14 — read this before picking a task:** `gh api repos/Abdo010101/PharmacyAttendence/pulls?state=open` currently lists PR **#1, #2** (TC-SEC-01 RBAC/tenant tests — two independent, overlapping implementations), **#3** (vulnerable transitive package remediation, zero-risk), **#5** (login/activate rate limiting, NFR-SEC-006), **#7** (employee list/get/edit/deactivate + branch edit/deactivate), **#9** (audit log entity/service), **#11** (X-Device-Id enforcement for AttendanceRole), **#13** (pure attendance engine, SRS §6/TC-CALC-01..07), **#15** (Flutter Riverpod/go_router/dio/drift deps + l10n), **#17** (OpenAPI/Swagger security scheme polish), **#19** (invite-regenerate endpoint). Every one of those already-implemented features is still marked "not started"/"partial" above only because nothing has merged to `main` yet — **this is a review/merge bottleneck, not missing work.** Recommended merge order: #3 first (zero-risk, no app code), then resolve the #1/#2 overlap (pick one, close/rebase the other), then #5, #7, #9 (re-check against #7's final shape), #11, #13, #15 (mobile-only, safe anytime), #17, #19.
- **No DB applied/verified:** migration exists but was not applied to a live PostgreSQL instance.
- **Tenant filter caveat:** global query filter uses `ICurrentUser.OrganizationId`; services still must explicitly scope by org and handle unauthenticated/system contexts carefully.
- **Auth hardening — fixes exist but unmerged:** rate limiting (PR #5) and `X-Device-Id` enforcement (PR #11) are implemented but not on `main` yet.
- **JWT dev key ephemeral:** if `Jwt:RsaPrivateKeyPem` not configured, RSA key is generated in memory; tokens invalid after restart. Configure persistent key before real environments.
- **RBAC/tenant integration tests — fix exists but unmerged:** TC-SEC-01 implemented twice over (PRs #1, #2), neither merged yet.
- **Api.Tests:** has 4 tests on `main` now (2 domain, 2 `/me` — this session); PRs #1/#2/#7/#9/#19 add many more once merged.
- **Vulnerable transitive packages — fix exists but unmerged:** PR #3 pins `System.Security.Cryptography.Pkcs`/`.Xml`, `Microsoft.Bcl.Cryptography`, `System.Text.Json` to patched versions; not on `main` yet.
- **Mobile default template:** `apps/mobile/lib/main.dart` still Flutter counter app; dependencies added in unmerged PR #15, feature screens not started.
- **Invite/employee flows — fixes exist but unmerged:** invite regenerate (PR #19), employee list/detail/edit/deactivate + branch edit/deactivate (PR #7).
- **OpenAPI security scheme polish — fix exists but unmerged:** PR #17.

## 6. Pending Tasks

**Before picking any task below, run `gh api repos/Abdo010101/PharmacyAttendence/pulls?state=open` and read each PR's actual diff (not just its title) — see §5's bolded note. Nearly everything here already has an open, unmerged PR; picking one of those again duplicates work (happened ~10 times between 2026-12-15 and 2026-12-24).**

### Immediate P1/M1
- [ ] Apply InitialCreate migration to local Postgres and smoke-test auth endpoints. (needs live Postgres — not feasible in a sandboxed session)
- [x] Add integration tests (WebApplicationFactory + test DB) for tenant isolation / TC-SEC-01-style RBAC tests — **implemented twice, as open unmerged PRs #1 and #2; needs a human to pick one and merge it**, not a third implementation.
- [ ] Add rate limiting for login/activate/events (NFR-SEC-006). — open unmerged PR #5.
- [ ] Enforce `X-Device-Id` for attendance-role protected endpoints. — open unmerged PR #11.
- [ ] Add invite regenerate, employee list/get/edit/deactivate, branch edit/deactivate. — open unmerged PRs #7 (CRUD), #19 (invite regenerate).
- [x] Add `/app/config`, `/me` contract alignment to SRS §10.2/10.3 as needed. — **done this session**: `/me` now returns `branches`+`settings`; `/app/config` already matched FR-GEN-003.
- [ ] Add audit log entity/service for auth/admin actions. — open unmerged PR #9.
- [ ] `PUT /employees/{id}/schedule` weekly schedule (FR-EMP-004) — genuinely unclaimed, no open PR touches it.
- [ ] Manager-branch-scope gap in `EmployeeService.CreateAsync`: a Manager can still assign an employee to a branch outside their own managed branches — genuinely unclaimed, flagged in PR #7's own diff but not fixed anywhere.

### P2/M2 (SRS)
- [ ] Pure attendance engine per §6 with TC-CALC-01..07. — open unmerged PR #13.
- [ ] Attendance events/check-in/out endpoints, idempotency, time reconstruction. — depends on #13 merging first; genuinely unclaimed otherwise.
- [ ] Hangfire jobs: exit-confirm, auto-checkout, max-session, request-expiry. — depends on the above.

### Flutter
- [ ] Add dependencies (Riverpod, go_router, dio, drift, flutter_secure_storage, localization, etc.). — open unmerged PR #15.
- [ ] Replace default template with clean-arch app shell and SRS M3 flows. — depends on #15 merging first (pubspec deps not on `main` yet).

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

- **🔴 Run `gh api repos/Abdo010101/PharmacyAttendence/pulls?state=open` and read every listed PR's actual file diff *before* picking a task, as a separate explicit step — not just by reading this doc's prose.** This exact instruction has been added to this file on 2026-12-15, 16, 17, 18, 19, 20, 21, and now 22/24, and has still failed to prevent a first-attempt duplicate pick on several of those dates (most recently 2026-12-24, TC-SEC-01 again, closed as PR #20) — because every one of those fixes lives only on an unmerged bot branch and this file's own copy on `main` never changes until something merges. **If you are reading this from `main` and it still only says this once, that confirms nothing has merged yet.** The root fix is out of any single session's hands: either merge the backlog (see §5), or move this check into the scheduled task's own stored prompt (outside this repo) as an explicit numbered step before "TASK SELECTION."
- Read `docs/SRS.md` selectively by milestone; do not reload entire file.
- Check `AGENTS.md` for commands/conventions and `development_progress.md` for current state.
- Current approved deviations/defaults: ASP.NET/Hangfire instead of NestJS/BullMQ; Android-first delivery priority; OI-1..14 defaults accepted unless user changes them.
- **.NET SDK availability:** some sandboxed sessions have no `dotnet` preinstalled. If `dotnet` is missing, `apt-get update && apt-get install -y dotnet-sdk-10.0` works (Ubuntu noble's own repo carries .NET 10) and needs no extra network allowance; `builds.dotnet.microsoft.com`/`dotnet-install.sh` are blocked by network policy.
- **Integration/service-level test pattern:** for a test that needs a real `AppDbContext` without a live Postgres, either (a) construct `AppDbContext` directly over an in-memory SQLite connection and call a controller/service method directly (see `MeControllerTests` — no ASP.NET host, no Hangfire needed), or (b) boot a full `WebApplicationFactory<Program>` with SQLite swapped in and Hangfire disabled via a `Hangfire:Enabled` config flag (see open PR #1 for that approach) — prefer (a) when you don't need the real HTTP/auth pipeline, since it touches zero shared infrastructure files and so can't conflict with other open PRs.
- There are no uncommitted changes outside the current session's branch; review `git status` before starting new work.
