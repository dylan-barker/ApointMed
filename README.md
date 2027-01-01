# ApointMed

Doctor appointment booking application. ASP.NET Core 10 API with PostgreSQL 18, and a Flutter app for Android, iOS and desktop web.

## Repository layout

```text
backend/ApointMed.Api/        ASP.NET Core Web API (vertical slices)
tests/ApointMed.Tests/        xUnit tests (unit, integration, architecture)
frontend/apointmed_flutter/   Flutter app (feature-first)
docs/                         Architecture, API, database and requirements docs
docker/postgres/              Local PostgreSQL init scripts
docker-compose.yml            PostgreSQL 18 and Mailpit (local mail catcher)
```

See `docs/architecture.md` for the full layout and `docs/implementation-plan.md` for the phased plan.

## Prerequisites

- .NET SDK 10 (`global.json` pins 10.0.100; newer SDKs are allowed via `rollForward: latestMajor`)
- Flutter stable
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
$env:ConnectionStrings__Default = "Host=localhost;Port=5432;Database=apointmed;Username=apointmed;Password=<POSTGRES_PASSWORD>"
```

or in bash:

```bash
export ConnectionStrings__Default="Host=localhost;Port=5432;Database=apointmed;Username=apointmed;Password=<POSTGRES_PASSWORD>"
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
| `Jwt:Issuer` / `Jwt:Audience` | `Jwt__Issuer`, `Jwt__Audience` | Access token issuer and audience (defaults `ApointMed` / `ApointMed.Client`) |
| `Jwt:AccessTokenMinutes` / `Jwt:RefreshTokenDays` | `Jwt__AccessTokenMinutes`, `Jwt__RefreshTokenDays` | Access token lifetime (default 15 minutes) and refresh token lifetime (default 14 days) |
| `PasswordReset:TokenLifetimeMinutes` | `PasswordReset__TokenLifetimeMinutes` | Password reset token lifetime (default 60 minutes) |
| `PasswordReset:ResetLink` | `PasswordReset__ResetLink` | Base link used in password reset emails (default `apointmed://reset-password`) |
| `AuthRateLimiting:PermitLimit` / `AuthRateLimiting:WindowSeconds` | `AuthRateLimiting__PermitLimit`, `AuthRateLimiting__WindowSeconds` | Per-IP fixed window limit for authentication endpoints (default 10 requests per 60 seconds) |
| `Privacy:NoticeVersion` | `Privacy__NoticeVersion` | Privacy notice version recorded on registration (default `1.0`) |
| `Smtp:Host` / `Smtp:Port` | `Smtp__Host`, `Smtp__Port` | SMTP server for outbound email (defaults point at local Mailpit: `localhost:1025`) |
| `Smtp:EnableSsl` / `Smtp:UserName` / `Smtp:Password` | `Smtp__EnableSsl`, `Smtp__UserName`, `Smtp__Password` | Optional SMTP transport security and credentials |
| `Smtp:FromAddress` / `Smtp:FromName` | `Smtp__FromAddress`, `Smtp__FromName` | Sender identity for outbound email |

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
dotnet ef database update --project backend/ApointMed.Api --startup-project backend/ApointMed.Api
```

The initial migration creates the `btree_gist` extension, so the database user must be allowed to
install extensions (the local `apointmed` superuser from docker-compose is). The schema is documented
in [`docs/database/erd.md`](docs/database/erd.md).

### 4. Run the backend

```bash
dotnet restore
dotnet build
dotnet test
dotnet run --project backend/ApointMed.Api
```

The API listens on <http://localhost:5080>.

- Health check: <http://localhost:5080/health>
- Swagger UI (Development): <http://localhost:5080/swagger>
- OpenAPI document (Development): <http://localhost:5080/openapi/v1.json>
- Sample slice: `GET /api/samples/greeting?name=Thandi`

### 5. Run the Flutter app

```bash
cd frontend/apointmed_flutter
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

- `docs/architecture.md` – repository layout
- `docs/architecture/` – short decision notes
- `docs/database/erd.md` – entity relationship diagram and database constraints
- `docs/backend.md` – backend requirements
- `docs/frontend.md` – Flutter requirements
- `docs/design.md` – design system
- `docs/implementation-plan.md` – phased delivery plan
