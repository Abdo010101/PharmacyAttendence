# Technical Decisions — Pharmacy Attendance

> Record approved deviations and key implementation decisions. Requirements remain governed by `docs/SRS.md` unless explicitly changed.

## TD-001 — Backend Stack Deviation (Approved)
- **Date:** 2026-11-22
- **SRS:** CON-3, §18.1 prescribe NestJS + Prisma + BullMQ/Redis.
- **Decision:** Use **ASP.NET Core (.NET 10, net10.0) + EF Core + PostgreSQL + Hangfire.PostgreSql**.
- **Rationale:** User requested ASP.NET; team preference; Hangfire provides persistent/idempotent job scheduling.
- **Impact:** Backend project structure and tooling differ; all SRS functional/security/business rules still apply.
- **Follow-up:** Keep attendance engine pure C#; maintain OpenAPI; ensure job reliability/idempotency (NFR-REL-003).

## TD-002 — Clean Architecture
- **Date:** 2026-11-22
- **Decision:** Backend uses Domain/Application/Infrastructure/Api layers.
- **Rationale:** Maintainability, testability, clear dependency direction.
- **Rule:** Domain no external deps; Application -> Domain; Infrastructure -> Application; Api -> Application+Infrastructure.

## TD-003 — JWT Signing
- **Date:** 2026-11-22
- **SRS:** NFR-SEC-004 allows RS256 or EdDSA.
- **Decision:** RS256 via RSA key.
- **Dev behavior:** ephemeral in-memory RSA key if `Jwt:RsaPrivateKeyPem` missing; tokens invalid after restart.
- **Follow-up:** configure persistent RSA key/cert for real environments.

## TD-004 — Password Hashing
- **Date:** 2026-11-22
- **SRS:** NFR-SEC-002 requires argon2id.
- **Decision:** `Isopoh.Cryptography.Argon2`, Argon2id config with memory >= 19 MiB, iterations >= 2.

## TD-005 — Background Jobs
- **Date:** 2026-11-22
- **Decision:** Hangfire.PostgreSql.
- **Rationale:** Simple ops, same Postgres infra, dashboard, persistent jobs.
- **Follow-up:** make all jobs idempotent; monitor execution delay < 30s (NFR-REL-003).

## TD-006 — Mobile Delivery Priority
- **Date:** 2026-11-22
- **Decision:** Android-first APK delivery priority; Flutter project keeps Android+iOS scaffolding.
- **SRS:** OI-13 default was both; user emphasized APK.
- **Follow-up:** keep platform abstractions intact for iOS phase.

## TD-007 — SRS Open Issues Defaults
- **Date:** 2026-11-22
- **Decision:** Accept SRS OI-1..14 defaults until client changes them.
- **Note:** implement configurable `[CONFIG]` values and feature flags where practical.

## TD-008 — Documentation Layout
- **Date:** 2026-11-23
- **Decision:** Use `docs/` for SRS, architecture, implementation plan, progress, and technical decisions; keep `AGENTS.md` at repo root for agent discovery.
- **Rationale:** Next OpenCode sessions can resume from repo files without chat history.
