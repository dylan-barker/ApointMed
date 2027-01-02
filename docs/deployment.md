# Deployment

The production topology is:

```text
Internet -> Caddy (TLS, 80/443) -> AppointMed API (internal :8080) -> PostgreSQL 18
```

`docker-compose.prod.yml` contains PostgreSQL, the API and Caddy. PostgreSQL
is not published on the host. Caddy obtains and renews TLS certificates for
`API_DOMAIN`.

## Environments

Use one env file and one Compose project name per environment. The example is
`deploy/env.example`; copy it to a gitignored file such as `.env.production`
or `.env.staging`.

Required values:

- `COMPOSE_PROJECT_NAME` (unique per environment on the same host)
- `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD`
- `API_DOMAIN` (DNS must point at the host before Caddy can obtain a
  certificate)
- `FRONTEND_ORIGIN` (exact browser origin allowed by CORS)
- `PASSWORD_RESET_LINK` (public frontend reset route)
- `JWT_SIGNING_KEY` (at least 32 characters; generate with
  `openssl rand -base64 48`)
- `SMTP_HOST`, `SMTP_PORT`, `SMTP_ENABLE_SSL`, `SMTP_FROM_ADDRESS`
- `SMTP_USERNAME`/`SMTP_PASSWORD` when the SMTP provider requires them

Optional values: `INITIAL_ADMIN_*` (set once to bootstrap the first
administrator, then remove the password from the deployed environment),
`OTLP_ENDPOINT`, `PRIVACY_NOTICE_VERSION`, `SMTP_FROM_NAME`, JWT issuer/audience
overrides.

## Secrets

Treat the env file as a secret: permissions `0600`, owned by the deploy user,
never committed. Prefer injecting variables from the clinic's secret manager
or a systemd `EnvironmentFile` created from that secret store. Rotate database,
JWT, SMTP and deployment credentials after staff changes and on any suspected
exposure. The API fails startup in Production when the JWT signing key is
missing or shorter than 32 characters.

## Build and first deploy

Run from the repository root on the deployment host:

```bash
cp deploy/env.example .env.production
# edit .env.production, then protect it
chmod 600 .env.production

docker compose --env-file .env.production -f docker-compose.prod.yml build

# Review the SQL that will be applied before running migrations.
bash scripts/migration-sql.sh

# Back up an existing database before any migration.
bash scripts/backup.sh

# Apply migrations explicitly. This runs the API image with --migrate and exits.
bash scripts/migrate.sh

docker compose --env-file .env.production -f docker-compose.prod.yml up -d
```

`scripts/migration-sql.sh` requires the .NET SDK and EF tools on the operator
machine. Review the generated `artifacts/migrations.sql`; never let an
unreviewed migration reach production. `scripts/migrate.sh` does not start the
web server and does not use `Database:MigrateOnStartup`. Do not enable
`Database__MigrateOnStartup` in production.

## TLS and reverse proxy

`deploy/Caddyfile` reverse-proxies the API and removes the server header.
Caddy stores certificates in the `caddy-data` volume. Back up that volume or
be prepared for certificate re-issuance after a host rebuild. The API applies
HSTS and HTTPS redirection outside Development/Testing and trusts forwarded
protocol headers only because the production Compose file sets
`ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` on an internal-only API service.
Do not publish the API port directly to the internet.

Verify after deployment:

```bash
curl -fsS https://$API_DOMAIN/health/live
curl -fsS https://$API_DOMAIN/health/ready
```

The readiness endpoint must return `Healthy` in milliseconds. Check a login
and a booking flow at the configured frontend origin, and confirm
`Access-Control-Allow-Origin` only accepts that origin.

## Staging and production

Staging should use the same Compose files, a separate database volume, a
separate domain, separate secrets and a separate `COMPOSE_PROJECT_NAME`.
Do not point staging at the production database or production SMTP
credentials. A staging host may run on a separate machine; Caddy reserves
80/443 on whichever host it runs on.

Deploy the same reviewed image or source revision to staging, run migrations
there, execute the acceptance checklist, and only then promote. The release
checklist and rollback steps are in `docs/release-and-rollback.md`.

## Backups and restore

Create a backup with:

```bash
ENV_FILE=.env.production bash scripts/backup.sh
```

Copy dumps to encrypted offsite storage and apply the approved retention
period. The backup script validates the archive with `pg_restore --list`.
Rehearse a restore into a temporary database with:

```bash
ENV_FILE=.env.production bash scripts/restore-rehearsal.sh backups/<file>.dump
```

The rehearsal creates a fresh database, restores with `--exit-on-error`,
checks that the core tables were restored, and drops the temporary database.

Recorded rehearsal on 2027-01-01 against the local PostgreSQL 18 Docker
instance after applying the Phase 12 migration:

```text
Restore rehearsal succeeded: tables=4 migrations=3 db=appointmed_restore_20270101190131_13266
```

The rehearsal was against the local development database, not an offsite
production backup. Run and record the same command against the real backup
target before launch.

For a disaster restore, stop the API, take a fresh backup, create a new
database, restore with `pg_restore --no-owner --no-privileges --exit-on-error`,
verify the readiness endpoint and core queries, then switch the connection
string. Do not restore over the live database without a verified fresh backup.
