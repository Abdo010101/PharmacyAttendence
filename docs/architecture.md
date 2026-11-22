# Architecture — Pharmacy Attendance

> Status: Draft/active. Source of truth for requirements: `docs/SRS.md`.  
> Stack deviation approved: ASP.NET Core + EF Core + Hangfire replaces SRS CON-3 (NestJS/Prisma/BullMQ). Functional/security rules remain SRS-binding.

## 1. System Overview

```text
Flutter Mobile App (Android-first, iOS scaffolded)
  - Riverpod / go_router / dio / drift
  - Native LocationTracker (Kotlin/Swift)
        │ HTTPS JSON (Bearer + X-Device-Id)
        │ FCM push
        ▼
ASP.NET Core Web API (.NET 10, Clean Architecture)
  - Controllers / Auth / RBAC / Validation
  - Application use-cases
  - Domain entities + pure attendance engine (§6)
  - EF Core + Hangfire + FCM integration
        │
        ├── PostgreSQL (primary data, Hangfire storage)
        └── Firebase Cloud Messaging
```

## 2. Backend Clean Architecture

| Layer | Project | Responsibility | Dependencies |
|---|---|---|---|
| Domain | `PharmacyAttendance.Domain` | Entities, enums, value objects, domain events, Result/Error, pure attendance engine | None |
| Application | `PharmacyAttendance.Application` | DTO/contracts, interfaces, validators, use-case orchestration, DI | Domain |
| Infrastructure | `PharmacyAttendance.Infrastructure` | EF Core/Postgres, repositories/services, Hangfire jobs, JWT/Argon2, FCM, DI | Application, Domain |
| API | `PharmacyAttendance.Api` | Controllers, middleware, auth policies, Swagger, startup wiring | Application, Infrastructure |

## 3. Mobile Architecture (Planned)

```text
apps/mobile/lib/
  core/      # config, DI, router, theme, network, errors, utils
  data/      # DTOs, remote/local datasources, drift, repository impls
  domain/    # entities, repository interfaces, use cases
  features/  # auth, consent, permissions, attendance, requests, live_board, reports, branches, employees, settings, notifications
  l10n/
```

- **State:** Riverpod.
- **Navigation:** go_router with role/auth/consent/force-update guards.
- **Networking:** dio, auth interceptor, refresh single-flight, error-code mapping (Appendix A).
- **Local:** drift for `pending_events`, `session_cache`, `branch_cache`, `time_anchor`; secure storage for tokens.
- **Native:** `LocationTracker` interface with Kotlin/Swift implementations (SRS CON-2).

## 4. Key Design Rules

- **Server authoritative:** worked hours/totals computed server-side only (CON-6, §6).
- **Pure attendance engine:** no DB/HTTP/clock inside engine; input events/settings/now, output intervals/totals.
- **Tenant isolation:** every tenant row carries `organization_id`; EF global filter + explicit service scoping + tests (DI-3, NFR-SEC-003).
- **Idempotency:** device events use `client_event_id` unique index; retries safe.
- **Audit/immutability:** attendance events immutable; audit logs append-only (NFR-SEC-012).
- **No PII/coords in push/logs:** NFR-SEC-009, NFR-OBS-001.

## 5. Security Architecture

- JWT RS256 (NFR-SEC-004), access 15 min, rotating refresh 30 days, reuse detection.
- Argon2id password hashing (NFR-SEC-002).
- RBAC policies: `OwnerOnly`, `ManagerOrOwner`, `AttendanceRole`; endpoint-level checks.
- `X-Device-Id` required for attendance-role device-bound flows.
- Rate limiting planned per NFR-SEC-006.
- SRS error shape: `{ "error": { "code", "message", "details" } }`.

## 6. Data/Jobs

- PostgreSQL primary store; EF Core migrations.
- Hangfire.PostgreSql for background jobs (exit-confirm, auto-checkout, max-session, request-expiry, retention, no-signal).
- All jobs must be idempotent and recover after restart (NFR-REL-003).

## 7. Current Implementation Snapshot

Implemented: auth basics, /me, /app/config, branch create/list, employee create+invite, device reset, initial EF migration, tenant filter, RBAC policies.  
Not yet: full M1 hardening, attendance engine, mobile features, integration tests, production DB verification. See `docs/development_progress.md`.
