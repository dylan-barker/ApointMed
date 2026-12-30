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

Build-time configuration lives in `config/`:

| Flavour | File | Default API URL |
| --- | --- | --- |
| Dev | `config/dev.json` | `http://localhost:5080` |
| Staging | `config/staging.json` | Replace with the real staging URL |
| Production | `config/production.json` | Replace with the real production URL |

On the Android emulator, use `http://10.0.2.2:5080` for the dev `API_BASE_URL`.

## Continuous integration

`.github/workflows/ci.yml` runs on pushes to `main` and pull requests:

- Backend: restore, build, `dotnet format --verify-no-changes`, test (integration tests use Testcontainers, so Docker must be available)
- Frontend: `flutter pub get`, `dart format --output=none --set-exit-if-changed .`, `flutter analyze`, `flutter test`

## Documentation

- `docs/architecture.md` – repository layout
- `docs/architecture/` – short decision notes
- `docs/database/erd.md` – entity relationship diagram and database constraints
- `docs/backend.md` – backend requirements
- `docs/frontend.md` – Flutter requirements
- `docs/design.md` – design system
- `docs/implementation-plan.md` – phased delivery plan
