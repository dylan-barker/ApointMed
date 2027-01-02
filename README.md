# AppointMed

[![CI](https://github.com/dylan-barker/AppointMed/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/dylan-barker/AppointMed/actions/workflows/ci.yml)

Doctor appointment booking application. ASP.NET Core 10 API with PostgreSQL 18, and a Flutter app for Android, iOS and desktop web.

This is a personal, public reference project, not a hosted clinic service. Screenshots and tests use seeded demo clinic data. Do not use real patient data with this repository.

## Screenshots

| Patient home | Book an appointment |
| --- | --- |
| ![AppointMed patient home with top navigation and a grouped upcoming-appointments panel](docs/screenshots/patient-home.webp) | ![AppointMed doctor selection step with search and doctor cards](docs/screenshots/booking-doctors.webp) |
| **Appointments** | **Clinic administration** |
| ![AppointMed month calendar with appointment dots and selected-day cards](docs/screenshots/appointments.webp) | ![AppointMed administrator clinic overview grouped into permission-filtered panels](docs/screenshots/admin-overview.webp) |

More screens, including dark mode and sign-in, are in [`docs/screenshots/`](docs/screenshots/).

## Features

- Patient registration, sign-in, password reset, profile management and privacy requests.
- Five-step booking flow: doctor, service, date, time, review and request receipt.
- Upcoming appointments as a month calendar with marked days and selected-day cards.
- Appointment details, rescheduling, cancellation and status tracking.
- Doctor schedule with confirm, complete and no-show actions.
- Administrator workflows for doctors, services, resources, working hours, holidays, blocked periods, booking policy, users, roles, reports and privacy requests.
- Rotation and replay protection for refresh tokens, role-based authorization, audit logging, rate limiting and security headers.
- Responsive Flutter layouts for phone, tablet and desktop web, with light and dark themes.

## Stack

- **Backend:** .NET 10, ASP.NET Core minimal APIs, EF Core, PostgreSQL 18, xUnit.
- **Frontend:** Flutter, Riverpod, GoRouter, Dio, flutter_secure_storage.
- **Delivery:** Docker, Caddy, GitHub Actions CI, gitleaks, Dependabot.

## Repository layout

```text
backend/AppointMed.Api/        ASP.NET Core Web API (vertical slices)
tests/AppointMed.Tests/        xUnit tests (unit, integration, architecture)
frontend/appointmed_flutter/   Flutter app (feature-first)
docs/                         Architecture, API, database and requirements docs
docker/postgres/              Local PostgreSQL init scripts
docker-compose.yml            PostgreSQL 18 and Mailpit (local mail catcher)
```

See `docs/architecture.md` for the full layout and `docs/implementation-plan.md` for the phased plan.

## Prerequisites

- .NET SDK 10 (`global.json` pins 10.0.100; newer SDKs are allowed via `rollForward: latestMajor`)
- Flutter 3.47.9 (pinned in CI; newer stable releases may require the `material_ui` migration)
- Docker (for local PostgreSQL and Mailpit)

## Getting started

### 1. Configure local secrets

Copy `.env.example` to `.env` and replace the password. `.env` is ignored by git.

```bash
cp .env.example .env
```

### 2. Start PostgreSQL and Mailpit

```bash
docker compose up -d
```

- PostgreSQL: `localhost:5432` (credentials from `.env`)
- Mailpit SMTP: `localhost:1025`
- Mailpit web UI: <http://localhost:8025>

Stop with `docker compose down` (add `-v` to remove the database volume).

### 3. Configure the backend

The API needs a connection string in `ConnectionStrings:Default`. Set it as an environment variable
(use the password from `.env`), for example in PowerShell:

```powershell
$env:ConnectionStrings__Default = "Host=localhost;Port=5432;Database=appointmed;Username=appointmed;Password=<POSTGRES_PASSWORD>"
```

or in bash:

```bash
export ConnectionStrings__Default="Host=localhost;Port=5432;Database=appointmed;Username=appointmed;Password=<POSTGRES_PASSWORD>"
```

Optional startup configuration:

| Setting | Environment variable | Purpose |
| --- | --- | --- |
| `Database:MigrateOnStartup` | `Database__MigrateOnStartup=true` | Apply EF Core migrations at startup (enabled by the `http` launch profile) |
| `Database:SeedDevelopmentData` | `Database__SeedDevelopmentData=true` | Seed reference data and sample doctors in Development only (enabled by the `http` launch profile) |
| `DevelopmentSeed:DoctorPassword` | `DevelopmentSeed__DoctorPassword=...` | Password for the two sample doctor accounts; doctors are skipped when unset |
| `InitialAdmin:Email` / `InitialAdmin:Password` | `InitialAdmin__Email`, `InitialAdmin__Password` | Create the first administrator on startup if the account does not exist |
| `InitialAdmin:FirstName` / `InitialAdmin:LastName` | `InitialAdmin__FirstName`, `InitialAdmin__LastName` | Optional name for the first administrator |
| `Jwt:SigningKey` | `Jwt__SigningKey` | HS256 signing key for access tokens, at least 32 characters. Required in Production; Development/Testing fall back to an ephemeral key when unset |
| `Jwt:Issuer` / `Jwt:Audience` | `Jwt__Issuer`, `Jwt__Audience` | Access token issuer and audience (defaults `AppointMed` / `AppointMed.Client`) |
| `Jwt:AccessTokenMinutes` / `Jwt:RefreshTokenDays` | `Jwt__AccessTokenMinutes`, `Jwt__RefreshTokenDays` | Access token lifetime (default 15 minutes) and refresh token lifetime (default 14 days) |
| `PasswordReset:TokenLifetimeMinutes` | `PasswordReset__TokenLifetimeMinutes` | Password reset token lifetime (default 60 minutes) |
| `PasswordReset:ResetLink` | `PasswordReset__ResetLink` | Base link used in password reset emails (default `appointmed://reset-password`) |
| `AuthRateLimiting:PermitLimit` / `AuthRateLimiting:WindowSeconds` | `AuthRateLimiting__PermitLimit`, `AuthRateLimiting__WindowSeconds` | Per-IP fixed window limit for authentication endpoints (default 10 requests per 60 seconds) |
| `Privacy:NoticeVersion` | `Privacy__NoticeVersion` | Privacy notice version recorded on registration (default `1.0`) |
| `Smtp:Host` / `Smtp:Port` | `Smtp__Host`, `Smtp__Port` | SMTP server for outbound email (defaults point at local Mailpit: `localhost:1025`) |
| `Smtp:EnableSsl` / `Smtp:UserName` / `Smtp:Password` | `Smtp__EnableSsl`, `Smtp__UserName`, `Smtp__Password` | Optional SMTP transport security and credentials |
| `Smtp:FromAddress` / `Smtp:FromName` | `Smtp__FromAddress`, `Smtp__FromName` | Sender identity for outbound email |
| `Observability:OtlpEndpoint` | `Observability__OtlpEndpoint` | Optional OTLP endpoint for metrics export |

Authentication endpoints live under `/api/auth`: `register`, `login`, `refresh`, `logout`, `forgot-password`,
`reset-password` and `me`. Refresh tokens are stored hashed, rotate on use, and the whole token family is revoked
when a previously used token is replayed, when logout is called, or when a password is reset.

The browser app uses `/api/auth/web/register`, `/api/auth/web/login`, `/api/auth/web/refresh`,
`/api/auth/web/logout` and `/api/auth/web/csrf`. Refresh and CSRF cookies are HttpOnly, Secure and
SameSite=Strict, and the access token stays in memory only. Refresh and logout requests send the
`X-CSRF-Token` header. CORS accepts only configured origins, the allowed methods and explicit request
headers.

Appointment times are shown in the clinic time zone returned by `GET /api/clinic/time-zone`
(`{ "timeZoneId": "Africa/Johannesburg" }`). The Flutter app converts booking timestamps to that zone.

Profile and clinic setup endpoints live under `/api/customers` (`/me` for the signed-in patient),
`/api/doctors`, `/api/specialties`, `/api/services`, `/api/resource-types` and `/api/resources`.
Patients can only view or update their own customer profile, and responses omit administrative fields
for non-administrators. Access to and changes of customer data are recorded in `AuditLogs` with the
acting user, correlation ID and old/new values.

Administrators with `reports.read` can fetch aggregate operational figures from
`GET /api/admin/reports?from=YYYY-MM-DD&to=YYYY-MM-DD`. The response includes bookings by status,
doctor and service, cancellation and no-show rates, and doctor utilisation, without patient details.

Migrations can also be applied manually:

```bash
dotnet ef database update --project backend/AppointMed.Api --startup-project backend/AppointMed.Api
```

The initial migration creates the `btree_gist` extension, so the database user must be allowed to
install extensions (the local `appointmed` superuser from docker-compose is). The schema is documented
in [`docs/database/erd.md`](docs/database/erd.md).

Privacy endpoints live under `/api/privacy`. A signed-in user can export their
own data and submit access or deletion requests. The admin queue is under
`/api/admin/privacy-requests` and requires `privacy.manage`. The app also links
the privacy notice from registration and account/profile screens, lets patients
submit requests, and gives administrators with `privacy.manage` a Privacy
requests screen. Expired refresh tokens and booking idempotency records are
cleaned by a daily background worker.

### 4. Run the backend

```bash
dotnet restore
dotnet build
dotnet test
dotnet run --project backend/AppointMed.Api
```

The API listens on <http://localhost:5080>.

- Health check: <http://localhost:5080/health>
- Readiness check: <http://localhost:5080/health/ready>
- Swagger UI (Development): <http://localhost:5080/swagger>
- OpenAPI document (Development): <http://localhost:5080/openapi/v1.json>
- Sample slice: `GET /api/samples/greeting?name=Thandi`

### 5. Run the Flutter app

```bash
cd frontend/appointmed_flutter
flutter pub get
flutter run --dart-define-from-file=config/dev.json
```

For the browser app, run with `-d chrome --web-port 8080` so the origin matches the development CORS
configuration.

Build-time configuration lives in `config/`:

| Flavour | File | Default API URL |
| --- | --- | --- |
| Dev | `config/dev.json` | `http://localhost:5080` |
| Staging | `config/staging.json` | Replace with the real staging URL |
| Production | `config/production.json` | Replace with the real production URL |

On the Android emulator, use `http://10.0.2.2:5080` for the dev `API_BASE_URL`.

## Documentation

- `deploy/env.example`, `docker-compose.prod.yml` and `backend/AppointMed.Api/Dockerfile` – staging/production topology and TLS proxy
- `scripts/migrate.sh`, `scripts/migration-sql.sh`, `scripts/backup.sh`, `scripts/restore-rehearsal.sh` – reviewed migrations, backup and restore rehearsal
- `deploy/observability/` – OTLP collector, Prometheus scrape and alert examples
- `tests/load/` – k6 slot-search and booking load tests
- `docs/deployment.md` – deployment, TLS, secrets, backups and restore
- `docs/operations.md` – health, metrics, alerts, workers and routine checks
- `docs/support.md` – support triage and escalation
- `docs/security-review.md` – OWASP API Top 10 review and scan results
- `docs/privacy/` – POPIA review, retention, data-rights and breach runbooks
- `docs/api-documentation/README.md` – API conventions and endpoint inventory
- `docs/acceptance-testing.md`, `docs/release-and-rollback.md`, `docs/launch-readiness.md` – launch gates

- `docs/architecture.md` – repository layout
- `docs/architecture/` – short decision notes
- `docs/database/erd.md` – entity relationship diagram and database constraints
- `docs/backend.md` – backend requirements
- `docs/frontend.md` – Flutter requirements
- `docs/design.md` – design system
- `docs/implementation-plan.md` – phased delivery plan

## Testing

```bash
dotnet test

cd frontend/appointmed_flutter
flutter pub get
flutter analyze
flutter test
```

The GitHub Actions CI workflow also verifies .NET formatting, Flutter formatting, dependency vulnerability checks and a full-history gitleaks scan.

## Security

Report vulnerabilities privately using the repository's GitHub Security Advisories; see [`SECURITY.md`](SECURITY.md). Never commit `.env` files, database passwords, JWT signing keys, SMTP credentials or administrator passwords. The engineering review is in [`docs/security-review.md`](docs/security-review.md).

## License

MIT © 2027 Dylan Barker. See [`LICENSE`](LICENSE).
