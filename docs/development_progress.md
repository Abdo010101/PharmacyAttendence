# Development Progress — Pharmacy Attendance

Last updated: 2026-12-19 (session end)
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

### P2/M2 — Attendance engine core (completed, 2026-12-19)
- Implemented the normative attendance engine from SRS §6 as a pure, I/O-free module in `PharmacyAttendance.Domain/AttendanceEngine/`, per the repo layout's "pure engine" note and the plan's §6/M2 step:
  - `GeoCalculator.HaversineMeters` — §6.1 distance.
  - `FixClassifier.Classify` — §6.2 fix classification (IGNORED_MOCK / IGNORED_LOW_ACCURACY / INSIDE / OUTSIDE / BUFFER), built directly against the existing `Branch`/`OrganizationSettings` entities (BR-1..BR-3) rather than new parallel config types.
  - `AttendanceEngine.Recompute` — §6.4 interval derivation state machine (ACTIVE_INSIDE / EXIT_PENDING / OUTSIDE), including BLIP logging (FR-ATT-005 AC1), backdated pause (BR-5), auto-resume (BR-6), and splitting OUTSIDE spans against approved EXIT request windows into `OutsidePermitted`/`OutsideUnpermitted` (BR-7).
  - `AttendanceEngine.ComputeTotals` — §6.5 totals/violations formula.
  - `AttendanceEngine.SessionLocalDate` — BR-12 (session belongs to the check-in's local date, even overnight).
- **Resolved spec ambiguity (documented in code):** §6.4's pseudocode comment "the outside tail after the exit is dropped" cites FR-ATT-007 (manual check-out), but §6.8 Example #6 (auto-checkout) requires that elapsed outside time still count toward violations. Implemented so manual `CHECK_OUT` from `OUTSIDE` drops the tail per FR-ATT-007 AC2 (no violation), while `AUTO_CHECKOUT_OUTSIDE`/`AUTO_CLOSED_MAX` from `OUTSIDE` still record that span for violation accounting — this satisfies every row of the §6.8 worked-example table simultaneously (see `AttendanceEngine.cs` comments and `AttendanceEngineRecomputeTests.TcCalc06_...`).
- **Explicitly out of scope this session** (not needed for a pure, I/O-free engine and left for later P2 work): §6.6 offline/time-reconstruction (needs device/API infra), §6.3 event types that don't affect interval derivation (`HEARTBEAT`, `PERMISSION_CHANGED`, `MOCK_DETECTED` as a stream event — `ComputeTotals` instead takes a raw mock-detected count), attendance events/check-in/out API endpoints, and the Hangfire jobs (exit-confirm, auto-checkout, max-session) that would call this engine. These remain in §6 Pending Tasks.
- Unit tests automate all seven §6.8 worked examples as `TcCalc01`..`TcCalc07`, plus `FixClassifier`/`GeoCalculator` coverage.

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
- `backend/src/PharmacyAttendance.Domain/AttendanceEngine/*` (`GeoCalculator.cs`, `LocationFix.cs`, `FixClassification.cs`, `FixClassifier.cs`, `AttendanceEventType.cs`, `AttendanceEvent.cs`, `ApprovedExitWindow.cs`, `AttendanceIntervalType.cs`, `AttendanceInterval.cs`, `AttendanceRecomputeResult.cs`, `AttendanceTotals.cs`, `AttendanceEngine.cs`)
- `backend/tests/PharmacyAttendance.Domain.Tests/AttendanceEngine/*` (`GeoCalculatorTests.cs`, `FixClassifierTests.cs`, `AttendanceEngineRecomputeTests.cs`)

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
| Attendance engine (§6) | Partial | Core pure engine (distance, fix classification, interval derivation, totals) done with TC-CALC-01..07; events/endpoints/Hangfire jobs not started |
| Flutter feature implementation | Not started | Only scaffold/folder structure |
| Tests | Minimal | 16 domain tests pass (2 pre-existing + 14 attendance-engine); no API/integration tests |

## 4. Tests Executed and Their Results

Executed on 2026-11-23 from `backend/`:

| Command | Result |
|---|---|
| `dotnet build PharmacyAttendance.slnx` | **PASS** — 0 errors, warnings only (transitive vulnerable packages: System.Security.Cryptography.Pkcs/Xml, Newtonsoft.Json) |
| `dotnet test PharmacyAttendance.slnx` | **PASS** — `PharmacyAttendance.Domain.Tests`: 2 passed, 0 failed, 0 skipped. `PharmacyAttendance.Api.Tests`: no tests discovered. |
| `flutter analyze/test` | **Not run** (mobile not implemented yet) |

Executed on 2026-12-19 from `backend/` (after installing `dotnet-sdk-10.0` via apt in this sandbox — see §8 note):

| Command | Result |
|---|---|
| `dotnet build PharmacyAttendance.slnx` | **PASS** — 0 errors, warnings only (same pre-existing 46 transitive-package warnings, unrelated to this change — see "Vulnerable transitive packages" below) |
| `dotnet test PharmacyAttendance.slnx` | **PASS** — `PharmacyAttendance.Domain.Tests`: 16 passed (2 pre-existing `ResultTests` + 14 new: `GeoCalculatorTests` x2, `FixClassifierTests` x5, `AttendanceEngineRecomputeTests` x7 = `TcCalc01`..`TcCalc07`), 0 failed. `PharmacyAttendance.Api.Tests`: no tests discovered (pre-existing, unrelated). |
| `flutter analyze/test` | **Not run** (no Flutter files touched) |

## 5. Known Bugs and Unresolved Issues

- **No DB applied/verified:** migration exists but was not applied to a live PostgreSQL instance.
- **Tenant filter caveat:** global query filter uses `ICurrentUser.OrganizationId`; services still must explicitly scope by org and handle unauthenticated/system contexts carefully.
- **Auth hardening incomplete:** no rate limiting (NFR-SEC-006), no `X-Device-Id` enforcement middleware, no full device-binding semantics for all attendance endpoints.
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
- [ ] Implement TC-SEC-01-style RBAC/tenant tests.
- [ ] Add rate limiting for login/activate/events (NFR-SEC-006).
- [ ] Enforce `X-Device-Id` for attendance-role protected endpoints.
- [ ] Add invite regenerate, employee list/get/edit/deactivate, branch edit/deactivate.
- [ ] Add `/app/config`, `/me` contract alignment to SRS §10.2/10.3 as needed.
- [ ] Add audit log entity/service for auth/admin actions.

### P2/M2 (SRS)
- [x] Pure attendance engine per §6 with TC-CALC-01..07. — Completed 2026-12-19, see §1.
- [ ] Attendance events/check-in/out endpoints, idempotency, time reconstruction (§6.6).
- [ ] Wire `AttendanceEngine.Recompute`/`ComputeTotals` into a persisted `AttendanceSession`/`AttendanceEvent` EF model + service.
- [ ] Hangfire jobs: exit-confirm, auto-checkout, max-session, request-expiry.
- [ ] `HEARTBEAT`/`PERMISSION_CHANGED`/tracking-status handling (§6.7), `NO_SIGNAL` overlay.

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
- **Before picking a task, always run `gh api repos/Abdo010101/PharmacyAttendence/pulls?state=open` as a discrete step** (not just reading this file's prose) — there is a history of daily sessions skipping this, re-implementing work an already-open unmerged PR covers, and having to close their own duplicate PR afterward. Check the actual open PR list and diffs, not just this file, since `main` only reflects what has actually been merged (nothing has been merged as of 2026-12-19 — every prior day's PR is still open on `main`, so this file can lag what's in flight).
- **Sandbox note (2026-12-19):** the `.NET SDK` is not preinstalled in the automated daily sandbox; `dotnet-sdk-10.0` was installed via `apt-get install -y dotnet-sdk-10.0` (Ubuntu noble package, no external download needed — the agent network proxy blocks `dotnetcli.azureedge.net`/`dot.net`/Microsoft CDN hosts). Future sessions likely need to repeat this if the sandbox is reset. Flutter SDK is likewise not preinstalled.
