# Development Progress — Pharmacy Attendance

Last updated: 2026-12-15 (daily bot session)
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

### P1/M1 — Auth Rate Limiting (2026-12-15, daily bot session)
- Implemented NFR-SEC-006 request-volume rate limiting, independent of the pre-existing AC2 failed-attempt account lockout (`ACCOUNT_LOCKED`, which only trips on wrong passwords):
  - Per-IP, via ASP.NET Core's built-in `Microsoft.AspNetCore.RateLimiting` middleware: `POST /auth/login` limited to 20 requests/15 min, `POST /auth/activate` to 5 requests/15 min, both partitioned by `RemoteIpAddress`. Rejections return `429` with the SRS error shape.
  - Per-mobile for login (5 requests/15 min), enforced in `AuthService.LoginAsync` via a new `IRateLimiter`/`InMemoryRateLimiter` fixed-window counter (single-instance; a multi-node deployment would need a shared store such as Redis instead), consuming a permit on every login attempt for that mobile regardless of whether the credentials are correct.
  - `events 120/min per device` from the same NFR-SEC-006 line is **not** implemented — no attendance-events endpoint exists yet (P2/M2, not started).
  - Added error code `RATE_LIMITED` (429, Arabic "محاولات كتير. جرب تاني بعد شوية."). This code is not in SRS Appendix A — the appendix has no generic "too many requests" entry — so it was added in the existing style as the closest reasonable interpretation of a required-but-unspecified error path, not as a new requirement.
- Added `InMemoryRateLimiterTests` and `AuthServiceLoginRateLimitTests` covering permit/reject, window reset, and per-key independence.
- **Process note:** this session initially re-implemented TC-SEC-01 RBAC/tenant tests (duplicating open PRs #1 and #2) before checking `gh api repos/Abdo010101/PharmacyAttendence/pulls?state=open` — the resulting branch/PR (#4) was closed as a duplicate without merging. Checked open PRs before picking this second task instead; confirmed none of #1/#2/#3 touch rate limiting.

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
- `backend/src/PharmacyAttendance.Application/Common/Interfaces/IRateLimiter.cs` (new, NFR-SEC-006)
- `backend/src/PharmacyAttendance.Infrastructure/Services/InMemoryRateLimiter.cs` (new, NFR-SEC-006)
- `backend/src/PharmacyAttendance.Infrastructure/DependencyInjection.cs` (registered `IRateLimiter`)
- `backend/src/PharmacyAttendance.Infrastructure/Services/AuthService.cs` (per-mobile login rate limit)
- `backend/src/PharmacyAttendance.Api/Program.cs` (per-IP `login-ip`/`activate-ip` rate limiter policies)
- `backend/src/PharmacyAttendance.Api/Controllers/AuthController.cs` (`[EnableRateLimiting]`, `RATE_LIMITED` → 429)
- `backend/tests/PharmacyAttendance.Api.Tests/TestSupport/*` (`SqliteTestDbContextFactory.cs`, `Fakes.cs`)
- `backend/tests/PharmacyAttendance.Api.Tests/InMemoryRateLimiterTests.cs`
- `backend/tests/PharmacyAttendance.Api.Tests/AuthServiceLoginRateLimitTests.cs`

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
| Tests | Growing | 2 domain tests + 6 Api.Tests (rate limiting) pass; no API/integration tests for auth/branches/employees yet |
| Rate limiting (NFR-SEC-006) | Partial | login (IP+mobile) and activate (IP) done; events N/A (no events endpoint yet) |

## 4. Tests Executed and Their Results

Executed on 2026-11-23 from `backend/`:

| Command | Result |
|---|---|
| `dotnet build PharmacyAttendance.slnx` | **PASS** — 0 errors, warnings only (transitive vulnerable packages: System.Security.Cryptography.Pkcs/Xml, Newtonsoft.Json) |
| `dotnet test PharmacyAttendance.slnx` | **PASS** — `PharmacyAttendance.Domain.Tests`: 2 passed, 0 failed, 0 skipped. `PharmacyAttendance.Api.Tests`: no tests discovered. |
| `flutter analyze/test` | **Not run** (mobile not implemented yet) |

Executed on 2026-12-15 (daily bot session) from `backend/` (.NET SDK installed via `apt-get install dotnet-sdk-10.0`; no live Postgres in this sandbox):

| Command | Result |
|---|---|
| `dotnet build PharmacyAttendance.slnx` | **PASS** — 0 errors, warnings only (same pre-existing transitive vulnerable packages, unchanged by this session) |
| `dotnet test PharmacyAttendance.slnx` | **PASS** — `PharmacyAttendance.Domain.Tests`: 2 passed. `PharmacyAttendance.Api.Tests`: 6 passed, 0 failed, 0 skipped (`InMemoryRateLimiterTests`, `AuthServiceLoginRateLimitTests`). |
| `flutter analyze/test` | **Not run** (no Flutter code touched this session) |

## 5. Known Bugs and Unresolved Issues

- **No DB applied/verified:** migration exists but was not applied to a live PostgreSQL instance.
- **Tenant filter caveat:** global query filter uses `ICurrentUser.OrganizationId`; services still must explicitly scope by org and handle unauthenticated/system contexts carefully.
- **Auth hardening partially complete:** rate limiting (NFR-SEC-006) now covers login (IP+mobile) and activate (IP) — see §1 2026-12-15 entry; still no `X-Device-Id` enforcement middleware, no full device-binding semantics for all attendance endpoints, and no rate limit for attendance events (endpoint doesn't exist yet).
- **Rate limiter is single-instance/in-memory:** `InMemoryRateLimiter` and the ASP.NET Core per-IP policies both hold state in the API process; a multi-instance deployment needs a shared backing store (e.g. Redis) instead.
- **`RATE_LIMITED` error code is not in SRS Appendix A:** added in the existing error-shape style since the appendix has no generic 429 entry; flag for confirmation if the SRS is revised.
- **JWT dev key ephemeral:** if `Jwt:RsaPrivateKeyPem` not configured, RSA key is generated in memory; tokens invalid after restart. Configure persistent key before real environments.
- **No RBAC/tenant integration tests:** TC-SEC-01 not implemented on `main` yet — open PRs [#1](https://github.com/Abdo010101/PharmacyAttendence/pull/1) and [#2](https://github.com/Abdo010101/PharmacyAttendence/pull/2) both already address this; review/merge one of those rather than re-implementing it (see §1 process note).
- **Api.Tests now covers rate limiting only:** still no integration/RBAC/tenant tests for auth, branches, or employees on `main` (pending #1/#2 above).
- **Vulnerable transitive packages:** warnings for `System.Security.Cryptography.Pkcs`, `System.Security.Cryptography.Xml`, `Newtonsoft.Json`; remediate during hardening.
- **Mobile default template:** `apps/mobile/lib/main.dart` still Flutter counter app; SRS mobile features not started.
- **Invite/employee flows incomplete:** no invite regenerate, no employee list/detail/edit/deactivate, no branch edit/deactivate, no manager-branch scope checks beyond basic role check.
- **No OpenAPI security scheme polish:** Swagger works but auth header/device header documentation not finalized.

## 6. Pending Tasks

### Immediate P1/M1
- [ ] Apply InitialCreate migration to local Postgres and smoke-test auth endpoints.
- [ ] Add integration tests (WebApplicationFactory + test DB) for register/login/refresh/activate/tenant isolation.
- [ ] Implement TC-SEC-01-style RBAC/tenant tests. **Do not re-implement from scratch** — open PRs [#1](https://github.com/Abdo010101/PharmacyAttendence/pull/1) and [#2](https://github.com/Abdo010101/PharmacyAttendence/pull/2) already do this; review/merge one of them first.
- [x] Add rate limiting for login/activate (NFR-SEC-006) — done 2026-12-15. Remaining: `events 120/min per device` once an attendance-events endpoint exists (P2/M2).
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
- **Before picking a task, run `gh api repos/Abdo010101/PharmacyAttendence/pulls?state=open` and skip anything an open PR already covers.** This file only reflects what's merged to `main`; several bot sessions' work (TC-SEC-01 tests, dependency remediation) is sitting in open, unmerged PRs (#1, #2, #3 as of 2026-12-15) and isn't reflected in the sections above yet.
