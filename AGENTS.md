# AGENTS.md — Pharmacy Attendance

## Source of Truth
- **Requirements:** `docs/SRS.md` (v1.0 draft, 2026-11-22). Do not invent requirements.
- **Progress:** `docs/development_progress.md` — read/update every session.
- **Architecture:** `docs/architecture.md`. **Plan:** `docs/implementation_plan.md`. **Decisions:** `docs/technical_decisions.md`.
- **Read SRS by relevant sections only** per milestone/task; do not reload all 1280 lines repeatedly. Always cite requirement IDs in code/tests/commits.

## Stack (Approved Deviation)
- **Mobile:** Flutter stable (Dart 3), Riverpod, go_router, dio, drift — `apps/mobile`.
- **Backend:** ASP.NET Core (.NET 10 SDK, `net10.0`) Clean Architecture, EF Core + PostgreSQL, Hangfire.PostgreSql, Serilog, Swashbuckle — `backend`.
- **SRS CON-3 deviation (approved):** NestJS/Prisma/BullMQ replaced by ASP.NET/EF Core/Hangfire. Functional/security/business rules remain SRS-binding.

## Repository Layout
```text
AGENTS.md
README.md
docs/
  SRS.md
  architecture.md
  implementation_plan.md
  development_progress.md
  technical_decisions.md
  adr/
backend/
  PharmacyAttendance.slnx
  src/
    PharmacyAttendance.Domain/          # Entities, enums, common, domain rules, pure engine
    PharmacyAttendance.Application/     # Contracts, interfaces, validators, DI
    PharmacyAttendance.Infrastructure/  # EF Core, services, Hangfire, DI
    PharmacyAttendance.Api/             # Controllers, middleware, auth wiring
  tests/
    PharmacyAttendance.Domain.Tests/
    PharmacyAttendance.Api.Tests/
apps/mobile/                            # Flutter scaffold (clean-arch folders created)
packages/geo_rules/                     # Shared geo test vectors (future)
```

## Commands
### Backend
```bash
cd backend
dotnet build PharmacyAttendance.slnx
dotnet test PharmacyAttendance.slnx
dotnet run --project src/PharmacyAttendance.Api
# EF migrations
DOTNET_ROOT=/usr/local/share/dotnet dotnet ef migrations add <Name> --project src/PharmacyAttendance.Infrastructure --startup-project src/PharmacyAttendance.Api --output-dir Persistence/Migrations
DOTNET_ROOT=/usr/local/share/dotnet dotnet ef database update --project src/PharmacyAttendance.Infrastructure --startup-project src/PharmacyAttendance.Api
```

### Mobile
```bash
cd apps/mobile
flutter pub get
flutter analyze
flutter test
flutter run
```

## Architecture Rules
- **Clean Architecture:** Domain has no external deps; Application depends on Domain; Infrastructure depends on Application; Api depends on Application+Infrastructure.
- **Server authoritative:** worked hours/totals computed server-side only (CON-6, §6).
- **Tenant isolation:** every tenant query scoped by `organization_id`; EF global filter is a safety net, not the only guard (DI-3, NFR-SEC-003).
- **IDs/errors:** SRS error codes and Arabic messages per Appendix A; API error shape `{error:{code,message,details}}`.
- **Config:** all `[CONFIG]` values from SRS §3 stored/configurable, never hard-coded.
- **No out-of-scope:** no payroll, route tracking, chat, paid SDKs without approval (§2.7, §18.5).

## Current Defaults
- Android-first delivery priority; Flutter project keeps Android+iOS scaffolding.
- JWT RS256 (NFR-SEC-004). Dev uses ephemeral RSA key if `Jwt:RsaPrivateKeyPem` not set.
- Hangfire.PostgreSql storage.
- SRS OI-1..14 defaults accepted unless changed.
