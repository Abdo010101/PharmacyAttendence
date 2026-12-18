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

### P1/M1 — `X-Device-Id` enforcement for attendance roles (2026-12-18, completed)
- SRS §10.1: "Auth: `Authorization: Bearer <access_token>`, plus header `X-Device-Id` for attendance roles" — an Employee/Manager request must send `X-Device-Id` matching the token's `device_id` claim (the device bound at login/activation per BR-15), or it's rejected as `DEVICE_NOT_BOUND` (403, Appendix A/line 826).
- Implemented as an ASP.NET Core authorization requirement attached to the existing `AttendanceRole` policy (`Program.cs`), so it applies automatically to any endpoint that uses that policy — none exist yet (no attendance endpoints until P2/M2), so this is infrastructure ready for when `POST /attendance/events` etc. land, not yet exercised by a real request in this repo.
  - `Api/Authorization/DeviceBoundRequirement.cs` — marker requirement.
  - `Api/Authorization/DeviceBoundAuthorizationHandler.cs` — compares the `X-Device-Id` header to the `device_id` claim; leaves the requirement pending (not an explicit `Fail()`) on mismatch so the failure is attributable in the result handler and other requirements (e.g. role checks) still evaluate independently.
  - `Api/Authorization/SrsAuthorizationMiddlewareResultHandler.cs` — custom `IAuthorizationMiddlewareResultHandler`; when the failure is specifically the device-bound requirement, writes the SRS error shape `{error:{code:"DEVICE_NOT_BOUND",...}}` with 403; every other authorization outcome (role failures, auth challenges) falls through unchanged to the framework's default `AuthorizationMiddlewareResultHandler`.
- Tests (`Authorization/DeviceBoundAuthorizationHandlerTests.cs`, `Authorization/SrsAuthorizationMiddlewareResultHandlerTests.cs`) cover: header matches claim → succeeds; header missing/mismatched/claim absent → fails; a device-bound failure produces the `DEVICE_NOT_BOUND` body; a non-device (role) failure is left to the default handler untouched.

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
- `backend/src/PharmacyAttendance.Api/Authorization/DeviceBoundRequirement.cs`
- `backend/src/PharmacyAttendance.Api/Authorization/DeviceBoundAuthorizationHandler.cs`
- `backend/src/PharmacyAttendance.Api/Authorization/SrsAuthorizationMiddlewareResultHandler.cs`
- `backend/src/PharmacyAttendance.Api/Program.cs` (register the handler/result handler; `AttendanceRole` policy now requires `DeviceBoundRequirement`)
- `backend/tests/PharmacyAttendance.Api.Tests/Authorization/DeviceBoundAuthorizationHandlerTests.cs`
- `backend/tests/PharmacyAttendance.Api.Tests/Authorization/SrsAuthorizationMiddlewareResultHandlerTests.cs`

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
| `X-Device-Id` enforcement | Done (infra only) | `AttendanceRole` policy enforces it; no endpoint uses that policy yet (no attendance endpoints until P2/M2) |
| Attendance engine (§6) | Not started | P2/M2 |
| Flutter feature implementation | Not started | Only scaffold/folder structure |
| Tests | Minimal | 2 domain tests pass; no API/integration tests |

## 4. Tests Executed and Their Results

Executed on 2026-11-23 from `backend/`:

| Command | Result |
|---|---|
| `dotnet build PharmacyAttendance.slnx` | **PASS** — 0 errors, warnings only (transitive vulnerable packages: System.Security.Cryptography.Pkcs/Xml, Newtonsoft.Json) |
| `dotnet test PharmacyAttendance.slnx` | **PASS** — `PharmacyAttendance.Domain.Tests`: 2 passed, 0 failed, 0 skipped. `PharmacyAttendance.Api.Tests`: no tests discovered. |
| `flutter analyze/test` | **Not run** (mobile not implemented yet) |

Executed on 2026-12-18 from `backend/` (`dotnet-sdk-10.0` installed via `apt-get` — no .NET SDK was preinstalled in this sandbox):

| Command | Result |
|---|---|
| `dotnet build PharmacyAttendance.slnx` | **PASS** — 0 errors, same pre-existing transitive-dependency warnings only |
| `dotnet test PharmacyAttendance.slnx` | **PASS** — `PharmacyAttendance.Domain.Tests`: 2 passed. `PharmacyAttendance.Api.Tests`: 6 passed, 0 failed, 0 skipped (new `Authorization/*` tests). |
| `flutter analyze/test` | **Not run** (no Flutter code touched) |

## 5. Known Bugs and Unresolved Issues

- **No DB applied/verified:** migration exists but was not applied to a live PostgreSQL instance.
- **Tenant filter caveat:** global query filter uses `ICurrentUser.OrganizationId`; services still must explicitly scope by org and handle unauthenticated/system contexts carefully.
- **Auth hardening incomplete:** no rate limiting (NFR-SEC-006 — open PR #5 on GitHub adds this, unmerged as of this session). `X-Device-Id` enforcement now exists (2026-12-18) on the `AttendanceRole` policy, but no endpoint uses that policy yet since no attendance/check-in endpoints exist (P2/M2 not started) — so it's untested against a real request end-to-end, only at the unit level.
- **JWT dev key ephemeral:** if `Jwt:RsaPrivateKeyPem` not configured, RSA key is generated in memory; tokens invalid after restart. Configure persistent key before real environments.
- **No RBAC/tenant integration tests:** TC-SEC-01 not implemented.
- **Api.Tests empty:** no integration tests yet.
- **Vulnerable transitive packages:** warnings for `System.Security.Cryptography.Pkcs`, `System.Security.Cryptography.Xml`, `Newtonsoft.Json`; remediate during hardening.
- **Mobile default template:** `apps/mobile/lib/main.dart` still Flutter counter app; SRS mobile features not started.
- **Invite/employee flows incomplete:** no invite regenerate, no employee list/detail/edit/deactivate, no branch edit/deactivate, no manager-branch scope checks beyond basic role check.
- **No OpenAPI security scheme polish:** Swagger works but auth header/device header documentation not finalized.

## 6. Pending Tasks

### Immediate P1/M1
- [ ] Apply InitialCreate migration to local Postgres and smoke-test auth endpoints.
- [ ] Add integration tests (WebApplicationFactory + test DB) for register/login/refresh/activate/tenant isolation.
- [ ] Implement TC-SEC-01-style RBAC/tenant tests. **Check open GitHub PRs before starting — as of 2026-12-18 this already has two open, unmerged attempts (see note in §8).**
- [ ] Add rate limiting for login/activate/events (NFR-SEC-006). **Open PR on GitHub as of 2026-12-18 — check before redoing.**
- [x] ~~Enforce `X-Device-Id` for attendance-role protected endpoints.~~ Done 2026-12-18 (see §1) — infrastructure only, no attendance endpoint exists yet to actually exercise it against a real request.
- [ ] Add invite regenerate, weekly schedule (FR-EMP-004). **Employee/branch list/get/edit/deactivate has an open PR on GitHub as of 2026-12-18 — check before redoing.**
- [ ] Add `/app/config`, `/me` contract alignment to SRS §10.2/10.3 as needed.
- [ ] Add audit log entity/service for auth/admin actions. **Open PR on GitHub as of 2026-12-18 — check before redoing.**
- [ ] `GET /audit` endpoint (FR-AUD-002), once the audit log PR above is merged.
- [ ] Wire `X-Device-Id`'s `AttendanceRole` policy (added 2026-12-18) into real endpoints once P2 attendance events exist, and add an end-to-end test that actually hits a policy-protected route with/without the header.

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
- **Before picking a task, always run `gh api repos/Abdo010101/PharmacyAttendence/pulls?state=open` (or the equivalent) first, as a separate explicit step — not just by reading this file's prose.** This file only reflects what's merged into `main`; it does NOT reflect work in-flight on other open, unmerged branches/PRs. On 2026-12-18 this session nearly duplicated TC-SEC-01 RBAC/tenant tests (already covered by two open PRs) by picking a task from this file's "Pending" list without checking GitHub first — caught only via the project's Notion status page, which both logs this exact mistake recurring across 2026-12-14 through 2026-12-17 and happened to be read as a required step of this session's own task prompt. This file's Pending list is edited by every bot session on its own branch and only reflects reality once that branch merges, so treat it as a *starting point*, then verify against open PRs before committing to a task.
- As of 2026-12-18, open unmerged PRs include: TC-SEC-01 RBAC/tenant tests (two competing implementations), vulnerable-dependency remediation, login/activate rate limiting, employee/branch list/get/edit/deactivate, and an audit log entity/service. Check `gh api .../pulls?state=open` for the current list rather than trusting this bullet as it ages.
- This sandbox has no .NET SDK preinstalled; `apt-get install -y dotnet-sdk-10.0` works (Ubuntu 24.04's own apt feed carries .NET 10) and is faster/more reliable than Microsoft's `dotnet-install.sh`, whose CDN hosts (`builds.dotnet.microsoft.com` etc.) are blocked by this environment's egress policy.
