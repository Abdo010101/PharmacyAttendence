# Development Progress — Pharmacy Attendance

Last updated: 2026-12-26 (autonomous daily session)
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

### P1/M1 — Weekly Schedule (FR-EMP-004, completed 2026-12-26)
- Added `PUT /api/v1/employees/{id}/schedule` (OwnerOnly) so an Owner can set an employee's weekly schedule: one entry per weekday (Sunday=0..Saturday=6, matching the org's Africa/Cairo week), each either a day off or a shift start/end plus the branch it applies to (one shift per day, per MVP scope).
- New `EmployeeScheduleEntry` domain entity (`ITenantEntity`) + `employee_schedule_entries` EF Core config/migration (`20261226072509_AddEmployeeWeeklySchedule`, generated, not applied to a live DB), unique index on `(UserId, Weekday)`.
- `IEmployeeService.SetScheduleAsync` validates: exactly 7 distinct weekdays present; a day-off entry has no shift/branch fields; a working day has both shift times (not equal) and a branch; every working-day branch id must be one the target employee is actually assigned to (`EmployeeBranch`, org-scoped) — a mismatch returns `NOT_FOUND`, not a 403/leak. The target cannot be an Owner (`VALIDATION_ERROR`). Cross-org employee ids resolve as `NOT_FOUND` via the existing tenant query filter, same pattern as `ResetDeviceAsync`. Re-calling the endpoint replaces the previous week's 7 rows (full-week upsert, not incremental).
- Out of scope, deliberately: BR-20/BR-21 late/early-minute calculations that *consume* this schedule (they belong with the attendance engine once sessions/events are persisted), and a `GET` endpoint for reading the schedule back (SRS §10.3 lists only the `PUT`).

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
- `backend/src/PharmacyAttendance.Domain/Entities/EmployeeScheduleEntry.cs` (new, 2026-12-26 — FR-EMP-004)
- `backend/src/PharmacyAttendance.Domain/Enums/Weekday.cs` (new, 2026-12-26)
- `backend/src/PharmacyAttendance.Application/DependencyInjection.cs`
- `backend/src/PharmacyAttendance.Application/Common/Interfaces/*` (`ICurrentUser.cs`, `IDateTimeProvider.cs`, `IUnitOfWork.cs`, `IPasswordHasher.cs`, `IJwtTokenService.cs`, `IAuthService.cs`, `IBranchService.cs`, `IEmployeeService.cs`)
- `backend/src/PharmacyAttendance.Application/Features/Auth/AuthContracts.cs`
- `backend/src/PharmacyAttendance.Application/Features/Branches/BranchContracts.cs`
- `backend/src/PharmacyAttendance.Application/Features/Employees/EmployeeContracts.cs`
- `backend/src/PharmacyAttendance.Infrastructure/DependencyInjection.cs`
- `backend/src/PharmacyAttendance.Infrastructure/Persistence/AppDbContext.cs`
- `backend/src/PharmacyAttendance.Infrastructure/Persistence/Configurations/*`
- `backend/src/PharmacyAttendance.Infrastructure/Persistence/Migrations/20261122220627_InitialCreate*`
- `backend/src/PharmacyAttendance.Infrastructure/Persistence/Migrations/20261226072509_AddEmployeeWeeklySchedule*` (new, 2026-12-26)
- `backend/src/PharmacyAttendance.Infrastructure/Persistence/Configurations/EmployeeScheduleEntryConfiguration.cs` (new, 2026-12-26)
- `backend/src/PharmacyAttendance.Infrastructure/Services/*` (`DateTimeProvider.cs`, `Argon2PasswordHasher.cs`, `JwtTokenService.cs`, `AuthService.cs`, `BranchService.cs`, `EmployeeService.cs` — `EmployeeService.cs` modified 2026-12-26, added `SetScheduleAsync`)
- `backend/src/PharmacyAttendance.Api/Program.cs`
- `backend/src/PharmacyAttendance.Api/appsettings.json`
- `backend/src/PharmacyAttendance.Api/Middleware/ExceptionHandlingMiddleware.cs`
- `backend/src/PharmacyAttendance.Api/Services/CurrentUser.cs`
- `backend/src/PharmacyAttendance.Api/Controllers/*` (`AuthController.cs`, `MeController.cs`, `AppController.cs`, `BranchesController.cs`, `EmployeesController.cs` — `EmployeesController.cs` modified 2026-12-26, added `PUT /{id}/schedule`)
- `backend/tests/PharmacyAttendance.Domain.Tests/ResultTests.cs`
- `backend/tests/PharmacyAttendance.Api.Tests/Features/Employees/EmployeeServiceScheduleTests.cs` (new, 2026-12-26)
- `backend/tests/PharmacyAttendance.Api.Tests/Features/Employees/ScheduleTestSupport/*` (new, 2026-12-26 — `FakeCurrentUser.cs`, `FakeDateTimeProvider.cs`, `TestDbContextFactory.cs`)
- `backend/tests/PharmacyAttendance.Api.Tests/PharmacyAttendance.Api.Tests.csproj` (modified, 2026-12-26 — added `Microsoft.EntityFrameworkCore.InMemory`)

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
| Branch/employee basics | Partial | Create/list branch, create employee+invite, reset device, weekly schedule (FR-EMP-004) implemented |
| EF migration | Created, not applied | InitialCreate + AddEmployeeWeeklySchedule generated; no local DB verified in this session |
| Tenant/RBAC hardening | Partial | Global filter + basic policies; TC-SEC-01 dedicated tests not yet merged (see open PRs #1/#2 — do not re-implement) |
| Attendance engine (§6) | Not started | P2/M2 — core pure engine implemented in unmerged PR #13, not yet in `main` |
| Flutter feature implementation | Not started | Only scaffold/folder structure |
| Tests | Partial | 2 domain tests + 11 API tests (`EmployeeServiceScheduleTests`, EF Core InMemory) pass in `main`; no attendance-engine/mobile tests in `main` yet |

## 4. Tests Executed and Their Results

Executed on 2026-12-26 from `backend/` (after installing the .NET 10 SDK — see §8):

| Command | Result |
|---|---|
| `dotnet build PharmacyAttendance.slnx` | **PASS** — 0 errors, warnings only (same pre-existing transitive vulnerable-package warnings: `System.Security.Cryptography.Pkcs/Xml`, `Microsoft.Bcl.Cryptography`, `System.Text.Json` — tracked as a separate pending item, do not re-fix, see §6/§8) |
| `dotnet test PharmacyAttendance.slnx` | **PASS** — `PharmacyAttendance.Domain.Tests`: 2 passed. `PharmacyAttendance.Api.Tests`: **11 passed, 0 failed** (new `EmployeeServiceScheduleTests` — FR-EMP-004). |
| `flutter analyze/test` | **Not run** (no Flutter code touched this session) |

## 5. Known Bugs and Unresolved Issues

- **No DB applied/verified:** migration exists but was not applied to a live PostgreSQL instance.
- **Tenant filter caveat:** global query filter uses `ICurrentUser.OrganizationId`; services still must explicitly scope by org and handle unauthenticated/system contexts carefully.
- **Auth hardening incomplete in `main`:** no rate limiting (NFR-SEC-006), no `X-Device-Id` enforcement middleware, no full device-binding semantics for all attendance endpoints. (Both exist in open, unmerged PRs #5 and #11 — see §6.)
- **JWT dev key ephemeral:** if `Jwt:RsaPrivateKeyPem` not configured, RSA key is generated in memory; tokens invalid after restart. Configure persistent key before real environments.
- **No RBAC/tenant integration tests in `main`:** TC-SEC-01 is implemented in open, unmerged PRs #1 and #2 (two overlapping approaches) — **do not re-implement a third time**, see §8.
- **Vulnerable transitive packages:** warnings for `System.Security.Cryptography.Pkcs`, `System.Security.Cryptography.Xml`, `Microsoft.Bcl.Cryptography`, `System.Text.Json`. Fixed in open, unmerged PR #3 — **do not re-implement**, see §8.
- **Mobile default template:** `apps/mobile/lib/main.dart` still Flutter counter app; SRS mobile features not started. (Dependencies added in open, unmerged PR #15.)
- **Invite/employee flows incomplete in `main`:** no invite regenerate, no employee list/detail/edit/deactivate, no branch edit/deactivate. (Covered in open, unmerged PRs #7 and #19.) Weekly schedule (FR-EMP-004) is now implemented directly in `main` (this session) — see §1.
- **No OpenAPI security scheme polish in `main`:** Swagger works but auth header/device header documentation not finalized. (Done in open, unmerged PR #17.)
- **.NET SDK not preinstalled in this sandbox:** every session so far has had to `apt-get install -y dotnet-sdk-10.0` before `dotnet build`/`test` would run (`dotnet-install.sh`'s own CDN hosts are blocked by the egress proxy; `packages.microsoft.com` and `api.nuget.org` are not).
- **Large unmerged PR backlog (see §8):** as of this session, 13 open PRs exist against `main` (none merged) implementing most of §6's items below. Read §8 before picking a task — do not re-implement something already open.

## 6. Pending Tasks

**Before picking any item below, run `gh api repos/Abdo010101/PharmacyAttendence/pulls?state=open` and check whether it is already covered by an open PR — see §8 for the current list.**

### Immediate P1/M1
- [ ] Apply InitialCreate + AddEmployeeWeeklySchedule migrations to local Postgres and smoke-test auth/schedule endpoints.
- [ ] Add integration tests (WebApplicationFactory + test DB) for register/login/refresh/activate — **TC-SEC-01 tenant/RBAC coverage already exists in open PRs #1/#2, do not re-implement.**
- [ ] Add rate limiting for login/activate/events (NFR-SEC-006) — **already in open PR #5, do not re-implement.**
- [ ] Enforce `X-Device-Id` for attendance-role protected endpoints — **already in open PR #11, do not re-implement.**
- [ ] Add invite regenerate, employee list/get/edit/deactivate, branch edit/deactivate — **already in open PRs #7/#19, do not re-implement.**
- [ ] Add `/app/config`, `/me` contract alignment to SRS §10.2/10.3 as needed — **already in open PR #21, do not re-implement.**
- [ ] Add audit log entity/service for auth/admin actions — **already in open PR #9, do not re-implement.**
- [x] ~~Weekly schedule (FR-EMP-004, `PUT /employees/{id}/schedule`)~~ — **done 2026-12-26, directly in `main`**, see §1.
- [ ] Remediate vulnerable transitive package warnings — **already in open PR #3, do not re-implement.**
- [ ] Fix the Manager-branch-scope gap in `EmployeeService.CreateAsync`/`UpdateAsync` (a Manager could assign an employee to a branch outside their own) — **already in open PR #23, do not re-implement.**

### P2/M2 (SRS)
- [ ] Pure attendance engine per §6 with TC-CALC-01..07 — **already in open PR #13 (Domain-only, pure), do not re-implement.**
- [ ] Attendance events/check-in/out endpoints, idempotency, time reconstruction — genuinely unclaimed, needs the engine from #13 merged first.
- [ ] Hangfire jobs: exit-confirm, auto-checkout, max-session, request-expiry — genuinely unclaimed, needs the above first.
- [ ] Wire BR-20/BR-21 late/early-minute calculations against the FR-EMP-004 schedule added this session, once attendance events/sessions are persisted.

### Flutter
- [ ] Add dependencies (Riverpod, go_router, dio, drift, flutter_secure_storage, localization, etc.) — **already in open PR #15, do not re-implement.**
- [ ] Replace default template with clean-arch app shell and SRS M3 flows — genuinely unclaimed.

## 7. Exact Next Steps

1. **The single highest-value next action is reviewing/merging the open PR backlog** (13 open, 0 merged as of 2026-12-26 — see §8 for the full list and suggested merge order). Every session that skips this and picks a new task first makes the backlog deeper.
2. **Start local Postgres** (Docker or local install) and set `ConnectionStrings:DefaultConnection` in `backend/src/PharmacyAttendance.Api/appsettings.Development.json` or user secrets.
3. **Apply migrations:**
   `cd backend && DOTNET_ROOT=/usr/local/share/dotnet dotnet ef database update --project src/PharmacyAttendance.Infrastructure --startup-project src/PharmacyAttendance.Api`
4. **Smoke test API:** run `dotnet run --project src/PharmacyAttendance.Api`, then test `POST /api/v1/auth/owner/register`, `POST /api/v1/auth/login`, `GET /api/v1/me`, `POST /api/v1/branches`, `POST /api/v1/employees`, `PUT /api/v1/employees/{id}/schedule`.
5. **After the backlog clears:** attendance events/check-in/out endpoints (needs #13 merged), the Hangfire jobs that drive them, or the Flutter app shell (needs #15 merged).

## 8. Notes for Next Session

- Read `docs/SRS.md` selectively by milestone; do not reload entire file.
- Check `AGENTS.md` for commands/conventions and `development_progress.md` for current state.
- Current approved deviations/defaults: ASP.NET/Hangfire instead of NestJS/BullMQ; Android-first delivery priority; OI-1..14 defaults accepted unless user changes them.
- **Before picking a task, run `gh api repos/Abdo010101/PharmacyAttendence/pulls?state=open` as an explicit, separate command — not just reading this file's prose.** This repo's companion Notion status page documents this exact mistake (picking a task already covered by an open PR) recurring across many prior daily sessions, specifically for TC-SEC-01 and dependency remediation; this session nearly repeated it for TC-SEC-01 a 14th time (opened PR #24, caught the duplication against #1/#2 only when reading the Notion page afterward, closed #24, and picked FR-EMP-004 — weekly schedule — instead, confirmed genuinely unclaimed by grepping every other open PR's file list). **This note has been added to every session's progress-doc edit since 2026-12-15 and has still not reached `main` because none of those PRs have merged — it only reached `main` this time because this session's own PR carries it.** As of 2026-12-26 the open, unmerged PRs are: #1/#2 (TC-SEC-01, overlapping), #3 (dependency remediation), #5 (rate limiting), #7 (employee/branch CRUD), #9 (audit log), #11 (X-Device-Id), #13 (attendance engine core), #15 (mobile deps), #17 (Swagger security), #19 (invite regenerate), #21 (/me contract), #23 (manager-branch-scope fix). Suggested merge order: #3 first (zero-risk), resolve the #1/#2 overlap, then #5, #7 (then port #23's fix into its `UpdateAsync`), #9, #11, #13, #15, #17, #19, #21, #23.
- The sandbox has no .NET SDK preinstalled; `which dotnet` fails until you run `curl -sSL https://packages.microsoft.com/config/ubuntu/24.04/packages-microsoft-prod.deb -o /tmp/p.deb && sudo dpkg -i /tmp/p.deb && sudo apt-get update && sudo apt-get install -y dotnet-sdk-10.0`. `dot.net`/`builds.dotnet.microsoft.com` (the official dotnet-install.sh script) are blocked by the egress proxy; `packages.microsoft.com` and `api.nuget.org` are reachable. `dotnet tool install --global dotnet-ef` also works and is needed for `migrations add` (which needs no live DB; only `database update` does).
- `gh pr create` fails here (GraphQL is blocked for this session); open PRs with `gh api repos/{owner}/{repo}/pulls -f title=... -f head=... -f base=... -f body=...` instead. `gh pr close`/state changes: `gh api -X PATCH repos/{owner}/{repo}/pulls/{n} -f state=closed`.
- There are uncommitted changes in the workspace; review `git status` before starting new work.
