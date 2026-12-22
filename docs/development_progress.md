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

### Invite regenerate (2026-12-22)
- Added `POST /api/v1/employees/{id}/invite` (ManagerOrOwner, FR-AUTH-003 AC4: "the Owner can
  regenerate a code, which invalidates the previous one"; also the mechanism FR-AUTH-006 uses
  for employee password reset).
- `EmployeeService.RegenerateInviteAsync`: generates a new 6-character invite code, overwrites
  `InviteCodeHash`/`InviteExpiresAt` (old code stops verifying immediately — invalidated per AC4),
  blocks it for Owner accounts and deactivated (`Inactive`) employees, and — for a caller with
  the `Manager` role — blocks regenerating another Manager's invite (FR-EMP-001 AC2) and requires
  the target employee to share at least one branch with the Manager (`EmployeeBranch` lookup),
  returning `NOT_FOUND` otherwise so a Manager can't probe for employees outside their branches.
- **Known gap, not fixed this session:** `AuthService.ActivateInviteAsync` is the activation
  endpoint this new invite code is redeemed against, and it only allows activation when the
  employee has **no currently-bound device** — if FR-AUTH-006 is used as a password reset for an
  employee who still has an active device binding, activation will fail with `DEVICE_NOT_BOUND`
  until the Owner/Manager also calls the existing `reset-device` endpoint first. This two-step
  sequence (reset-device, then regenerate-invite) works today but isn't documented anywhere
  user-facing; a future session should either document it explicitly or extend
  `ActivateInviteAsync` to allow password-reset-style re-activation without unbinding first.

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
- `backend/src/PharmacyAttendance.Application/Common/Interfaces/IEmployeeService.cs` (added `RegenerateInviteAsync`)
- `backend/src/PharmacyAttendance.Infrastructure/Services/EmployeeService.cs` (added `RegenerateInviteAsync`)
- `backend/src/PharmacyAttendance.Api/Controllers/EmployeesController.cs` (added `POST /api/v1/employees/{id}/invite`)
- `backend/tests/PharmacyAttendance.Api.Tests/EmployeeServiceInviteTests.cs` (new, 8 tests)
- `backend/tests/PharmacyAttendance.Api.Tests/PharmacyAttendance.Api.Tests.csproj` (added `Microsoft.EntityFrameworkCore.Sqlite`, test-only)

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
| Branch/employee basics | Partial | Create/list branch, create/invite-regenerate employee, reset device implemented |
| EF migration | Created, not applied | InitialCreate generated; no local DB verified in this session |
| Tenant/RBAC hardening | Partial | Global filter + basic policies; no TC-SEC-01 tests yet on `main` (see note below — already covered in unmerged PRs #1/#2) |
| Attendance engine (§6) | Not started | P2/M2 |
| Flutter feature implementation | Not started | Only scaffold/folder structure |
| Tests | Partial | 2 domain tests + 8 API-layer service tests (invite regenerate) pass on `main`; more exist in unmerged PRs |

## 4. Tests Executed and Their Results

Executed on 2026-12-22 from `backend/` (`.NET 10 SDK` installed via `apt-get install -y dotnet-sdk-10.0` for this session — none was preinstalled):

| Command | Result |
|---|---|
| `dotnet build PharmacyAttendance.slnx` | **PASS** — 0 errors, warnings only (transitive vulnerable packages: `System.Security.Cryptography.Pkcs/Xml`, `Microsoft.Bcl.Cryptography`, `System.Text.Json`; already fixed in unmerged PR #3) |
| `dotnet test PharmacyAttendance.slnx` | **PASS** — `PharmacyAttendance.Domain.Tests`: 2 passed. `PharmacyAttendance.Api.Tests`: 8 passed (new `EmployeeServiceInviteTests`), 0 failed, 0 skipped. |
| `flutter analyze/test` | **Not run** (no Flutter files touched this session) |

Previously executed on 2026-11-23: build PASS, 2 domain tests passed, `Api.Tests` had no tests discovered.

## 5. Known Bugs and Unresolved Issues

- **No DB applied/verified:** migration exists but was not applied to a live PostgreSQL instance.
- **Tenant filter caveat:** global query filter uses `ICurrentUser.OrganizationId`; services still must explicitly scope by org and handle unauthenticated/system contexts carefully.
- **Auth hardening incomplete:** no rate limiting (NFR-SEC-006), no `X-Device-Id` enforcement middleware, no full device-binding semantics for all attendance endpoints.
- **JWT dev key ephemeral:** if `Jwt:RsaPrivateKeyPem` not configured, RSA key is generated in memory; tokens invalid after restart. Configure persistent key before real environments.
- **No RBAC/tenant integration tests on `main`:** TC-SEC-01 not merged yet — **already implemented in open PRs #1 and #2** (see §8 below); don't re-implement, review/merge one of those instead.
- **Vulnerable transitive packages:** warnings for `System.Security.Cryptography.Pkcs`, `System.Security.Cryptography.Xml`, `Microsoft.Bcl.Cryptography`, `System.Text.Json` — **already fixed in open PR #3** (zero-risk, pin-only); don't re-implement.
- **Mobile default template:** `apps/mobile/lib/main.dart` still Flutter counter app; SRS mobile features not started. Riverpod/go_router/dio/drift deps already added in open PR #15 — don't re-add.
- **Invite/employee flows partially complete:** invite regenerate added this session (2026-12-22); employee list/detail/edit/deactivate and branch edit/deactivate already implemented in open PR #7, weekly schedule (FR-EMP-004) still nowhere. No manager-branch scope checks on `EmployeeService.CreateAsync`'s requested `BranchIds` (a Manager could still assign an employee to a branch outside their own) — tracked as a remaining gap, not yet fixed anywhere.
- **No OpenAPI security scheme polish on `main`:** already done in open PR #17 — don't re-implement.
- **No rate limiting / `X-Device-Id` enforcement / audit log on `main`:** already done in open PRs #5, #11, #9 respectively — don't re-implement.
- **Attendance engine not on `main`:** pure engine core (§6.1/6.2/6.4/6.5, TC-CALC-01..07) already implemented in open PR #13 — don't re-implement; persistence/endpoints/Hangfire jobs genuinely still need doing once #13 is merged.

## 6. Pending Tasks

**⚠️ BEFORE PICKING ANY TASK BELOW, RUN THIS FIRST, AS ITS OWN STEP — NOT JUST BY READING THIS FILE:**
```
gh api repos/Abdo010101/PharmacyAttendence/pulls?state=open
```
As of 2026-12-22 there are **10 open, unmerged PRs** sitting against `main` (#1, #2, #3, #5, #7, #9, #11, #13, #15, #17), each already implementing one of the items that used to be in this list (TC-SEC-01 tests, dependency fix, rate limiting, employee/branch CRUD, audit log, X-Device-Id enforcement, attendance engine core, mobile deps, Swagger security). **None have been merged, ever.** This exact file has said so, in some form, every day since 2026-12-14, and a new from-`main` session still can't see any of that *code* — only this doc and the Notion status page warn about it, and both have been read-but-not-re-checked-as-a-discrete-step often enough that the same duplicate work has happened **eight times** (2026-12-15, 16, 17 ×2, 18, 19, 20, 21, 22). If you are an automated session reading this: run the `gh api ...pulls?state=open` command above as a literal, separate tool call before touching any file, every single time, no exceptions — reading this paragraph is not a substitute for running it.

### Immediate P1/M1 (confirm against the open-PR list above before starting any of these — most already have a PR)
- [ ] Apply InitialCreate migration to local Postgres and smoke-test auth endpoints (needs live Postgres, not done in any PR).
- [ ] Add integration tests (WebApplicationFactory + test DB) for register/login/refresh/activate flows specifically (PRs #1/#2 cover branches/employees RBAC+tenant isolation, not the auth flows themselves).
- [ ] ~~Implement TC-SEC-01-style RBAC/tenant tests~~ — done in open PRs #1/#2, needs review/merge, not re-implementation.
- [ ] ~~Add rate limiting~~ — done in open PR #5.
- [ ] ~~Enforce `X-Device-Id`~~ — done in open PR #11.
- [ ] ~~Add employee list/get/edit/deactivate, branch edit/deactivate~~ — done in open PR #7. ~~Invite regenerate~~ — done this session (2026-12-22).
- [ ] Add weekly schedule (`PUT /employees/{id}/schedule`, FR-EMP-004) — still nowhere, genuinely new.
- [ ] Fix `EmployeeService.CreateAsync` to verify a Manager's requested `BranchIds` are within their own assigned branches (gap noted in PR #7, still unfixed anywhere).
- [ ] Add `/app/config`, `/me` contract alignment to SRS §10.2/10.3 as needed — still nowhere, genuinely new (small).
- [ ] ~~Add audit log entity/service~~ — done in open PR #9.

### P2/M2 (SRS)
- [ ] ~~Pure attendance engine per §6 with TC-CALC-01..07~~ — done in open PR #13 (domain layer only).
- [ ] Attendance events/check-in/out endpoints, idempotency, time reconstruction — needs #13 merged first (depends on its engine code).
- [ ] Hangfire jobs: exit-confirm, auto-checkout, max-session, request-expiry — needs the above.

### Flutter
- [ ] ~~Add dependencies~~ — done in open PR #15.
- [ ] Replace default template with clean-arch app shell and SRS M3 flows — needs #15 merged first (depends on its pubspec changes), or redo the dependency step if working from a from-`main` session.

## 7. Exact Next Steps

**The single highest-value next action is still: someone needs to actually review and merge the 10-PR backlog.** Every "exact next step" below is already *done* in some open, unmerged PR — none of it can land on `main` by a new session re-implementing it again. Recommended merge order (least to most risk of conflicting with another open PR): #3 (dependency pins, zero code change) → pick one of #1/#2 for TC-SEC-01 (they overlap, review both, merge one) → #5 (rate limiting) → #7 (employee/branch CRUD) → #9 (audit log — re-check it still compiles against whatever #7 lands as) → #11 (X-Device-Id) → #13 (attendance engine, Domain-only, low conflict risk) → #15 (mobile deps, touches no backend file) → #17 (Swagger security) → this session's invite-regenerate commit (already on `main` if you're reading this after it merged).

Once the backlog is actually on `main`:
1. **Start local Postgres** (Docker or local install) and set `ConnectionStrings:DefaultConnection` in `backend/src/PharmacyAttendance.Api/appsettings.Development.json` or user secrets.
2. **Apply migration:**
   `cd backend && DOTNET_ROOT=/usr/local/share/dotnet dotnet ef database update --project src/PharmacyAttendance.Infrastructure --startup-project src/PharmacyAttendance.Api`
3. **Smoke test API:** run `dotnet run --project src/PharmacyAttendance.Api`, then test `POST /api/v1/auth/owner/register`, `POST /api/v1/auth/login`, `GET /api/v1/me`, `POST /api/v1/branches`, `POST /api/v1/employees`.
4. **Weekly schedule** (FR-EMP-004) and the Manager-branch-scope gap in `EmployeeService.CreateAsync` (see §6) — both genuinely new, not covered anywhere.
5. **Wire the attendance engine** (from #13, once merged) into a real `AttendanceSession`/`AttendanceEvent` EF model + check-in/out/events endpoints, then the Hangfire jobs that drive it.
6. **Flutter:** once #15 is merged, build the clean-arch app shell (riverpod providers, go_router routes) and the first real screen (login) against the existing backend auth endpoints.

## 8. Notes for Next Session

- Read `docs/SRS.md` selectively by milestone; do not reload entire file.
- Check `AGENTS.md` for commands/conventions and `development_progress.md` for current state.
- Current approved deviations/defaults: ASP.NET/Hangfire instead of NestJS/BullMQ; Android-first delivery priority; OI-1..14 defaults accepted unless user changes them.
- This sandbox had no .NET SDK preinstalled; `dotnet-sdk-10.0` was installed via `apt-get` this session (Ubuntu 24.04's `noble-updates` repo has it, and this worked every session from 2026-12-14 onward — some sessions wasted time trying Microsoft's own install script/CDN first, which this sandbox's network policy blocks; go straight to `apt-get install -y dotnet-sdk-10.0`).
- **⚠️ Run `gh api repos/Abdo010101/PharmacyAttendence/pulls?state=open` as a separate, explicit command before picking any task below — not after implementing one, and not by relying on having read this file or the Notion status page.** As of 2026-12-22 this has caused duplicate, wasted work (implement → build/test → push → open PR → *then* discover the duplicate) in 8 out of the last 8 daily sessions on this repo (2026-12-15 through 2026-12-22), because every previous fix for this was written into a daily bot PR branch that was never merged to `main`, so each new session starting fresh from `main` never saw it. This session hit it too (opened and closed PR #18, a duplicate of #1/#2, before re-reading this note and finally running the check). If this keeps happening after this paragraph too: the fix needs to move outside this repo entirely (e.g., into the scheduled task's own stored prompt, as an explicit numbered step before "TASK SELECTION" — something that survives regardless of what's merged here) or the backlog just needs to get merged so this paragraph reaches a session that can act on it before branching.
