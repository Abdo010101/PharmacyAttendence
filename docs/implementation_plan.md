# Implementation Plan — Pharmacy Attendance

> Source of truth for requirements: `docs/SRS.md`.  
> Approved stack deviation: ASP.NET Core + EF Core + Hangfire (instead of NestJS/Prisma/BullMQ).  
> Delivery priority: Android-first APK, keep Flutter cross-platform structure.

## Phase P0 — Bootstrap (Completed)
- [x] Read SRS, produce analysis/design/plan.
- [x] Confirm stack deviation and monorepo.
- [x] Create repo skeleton, SRS copy, docs, backend solution, Flutter scaffold.

## Phase P1 — Backend Foundation / SRS M1 (In Progress)
**Goal:** secure multi-tenant auth/org foundation with Swagger.

- [x] Clean Architecture projects and DI.
- [x] Core domain entities/configs: Organization, Settings, User, Branch, EmployeeBranch, Device, RefreshToken.
- [x] EF Core DbContext + initial migration.
- [x] Auth: owner register, login, refresh rotation/reuse detection, activate invite, logout.
- [x] `/me`, `/app/config`.
- [x] Branch create/list, employee create+invite, device reset.
- [x] JWT RS256, Argon2id, RBAC policies, tenant query filter.
- [ ] Apply migration to local Postgres and smoke test.
- [ ] Rate limiting (NFR-SEC-006), `X-Device-Id` enforcement.
- [ ] Invite regenerate, employee/branch CRUD completion.
- [ ] Integration tests, TC-SEC-01 tenant/RBAC isolation.
- [ ] Swagger auth/security scheme polish.

**Acceptance:** FR-AUTH-001..005 basics, tenant isolation tests, Swagger lists M1 endpoints.

## Phase P2 — Attendance Engine / SRS M2
- [ ] Pure C# attendance engine per §6 (classify, recompute, totals).
- [ ] Shared geo test vectors in `packages/geo_rules`.
- [ ] Attendance entities: sessions/events/intervals.
- [ ] Endpoints: check-in/out/events/current/history.
- [ ] Hangfire jobs: exit-confirm, auto-checkout, max-session; idempotent.
- [ ] TC-CALC-01..07, TC-ATT-10/11/12/20 API-level.

## Phase P3 — Flutter Shell / SRS M3
- [ ] Flutter deps: Riverpod, go_router, dio, drift, secure storage, l10n.
- [ ] App bootstrap, env/config, theme, role routing.
- [ ] Auth/consent/profile screens S-01..S-06,S-14.
- [ ] FR-GEN-001..004 basics.

## Phase P4 — Native Tracking / SRS M4
- [ ] `LocationTracker` abstraction + Android/iOS implementations.
- [ ] Permissions wizard S-07.
- [ ] Offline drift queue, time anchor, sync.
- [ ] Field checklist §18.4 on Android device first.

## Phase P5 — Employee Attendance / SRS M5
- [ ] S-08..S-13, timer sync, local notifications/actions.
- [ ] TC-ATT-01..03 on device.

## Phase P6 — Admin/Manager/Requests/Live / SRS M6
- [ ] Branches/employees/schedules/settings.
- [ ] Requests workflow and inbox.
- [ ] Live board, push notifications.
- [ ] TC-REQ-01..04.

## Phase P7 — Reports/Audit / SRS M7
- [ ] Monthly/timeline/violations/CSV.
- [ ] Audit log and retention jobs.

## Phase P8 — Hardening/Release / SRS M8
- [ ] Security hardening, ASVS/MASVS checklists.
- [ ] Perf/battery/reliability validation.
- [ ] Store readiness, privacy/legal, internal track.

## Definition of Done (all tasks)
- Build/analyze clean; tests added with requirement IDs.
- No hard-coded strings/config; `[CONFIG]` respected.
- API changes reflected in OpenAPI and mobile client contracts.
- No out-of-scope features.
