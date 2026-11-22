# Pharmacy Attendance

Monorepo for the Pharmacy Staff Attendance MVP (SRS: `docs/SRS.md`).

## Stack

- **Mobile:** Flutter (Dart 3, Riverpod, go_router, dio, drift) — `apps/mobile`
- **Backend:** ASP.NET Core (.NET 10 SDK, net10.0) Clean Architecture + EF Core + PostgreSQL + Hangfire — `backend`
- **Shared:** Geo-rule test vectors — `packages/geo_rules`

> **SRS deviation (approved by user):** Backend stack changed from SRS CON-3 (NestJS/Prisma/BullMQ) to ASP.NET Core + EF Core + Hangfire. Functional/security/business rules remain governed by `docs/SRS.md`.

## Backend structure

```text
backend/
  PharmacyAttendance.slnx
  src/
    PharmacyAttendance.Domain/          # Entities, value objects, enums, domain rules, pure attendance engine
    PharmacyAttendance.Application/     # Use cases, DTOs, validators, interfaces, DI
    PharmacyAttendance.Infrastructure/  # EF Core/Postgres, Hangfire, external services, DI
    PharmacyAttendance.Api/             # Controllers, middleware, auth, Swagger, Program.cs
  tests/
    PharmacyAttendance.Domain.Tests/
    PharmacyAttendance.Api.Tests/
```

## Mobile structure

```text
apps/mobile/lib/
  core/      # config, DI, router, theme, network, errors, utils
  data/      # DTOs, datasources, repository implementations, drift
  domain/    # entities, repository interfaces, use cases
  features/  # auth, attendance, requests, live_board, reports, branches, employees, settings, notifications
  l10n/      # AR/EN ARB files
```

## Quick start

### Backend

```bash
cd backend
dotnet build PharmacyAttendance.slnx
dotnet run --project src/PharmacyAttendance.Api
```

Configure `ConnectionStrings:DefaultConnection` and `Jwt:SigningKey` before running real environments.

### Mobile

```bash
cd apps/mobile
flutter pub get
flutter run
```

## Status

- [x] Monorepo bootstrap
- [x] ASP.NET Clean Architecture skeleton (compiles)
- [x] Flutter app scaffold created
- [ ] P1 backend foundation: auth/RBAC/tenant/schema/OpenAPI
- [ ] P2 attendance engine + jobs
- [ ] P3-P8 mobile/features/hardening per SRS milestones
