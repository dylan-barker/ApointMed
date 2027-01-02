# Operations

## Health and monitoring

| Endpoint | Meaning |
| --- | --- |
| `GET /health/live` | Process liveness; no database dependency. |
| `GET /health` | Liveness alias. |
| `GET /health/ready` | Readiness including the PostgreSQL check. |

The API emits structured Serilog request logs with `CorrelationId`, status and
elapsed time. It also exports OpenTelemetry metrics when
`Observability:OtlpEndpoint` is configured. The metrics include:

- ASP.NET Core HTTP server metrics for request count, errors, latency and
  status codes (including `409` conflicts).
- `appointmed.background_jobs.runs` with `job` and `outcome` labels for
  `expire_pending_bookings` and `data_retention`.

`deploy/observability/` contains an example OTLP Collector, Prometheus scrape
configuration and alert rules. Point `OTLP_ENDPOINT` at the collector (for
example `http://otel-collector:4317`) or at a managed OTLP-compatible backend.
The collector/Prometheus configurations are examples; the clinic must choose
and operate a real metrics backend, retention period and Alertmanager
receiver.

## Alerts

`deploy/observability/alerts.yml` defines:

- AppointMed API 5xx error rate above 1% for 5 minutes.
- AppointMed API p95 request latency above 1 second for 10 minutes.
- AppointMed 409 conflict rate above one per second for 10 minutes.
- Any failed background-job run in 15 minutes.
- The metrics collector target being down for 5 minutes.

When an alert fires, check the correlation ID in logs, the readiness endpoint
and the relevant runbook:

- **5xx / latency:** check `/health/ready`, recent deployment, database
  saturation, connection pool errors and the load report. Roll back if the
  alert started with a release.
- **409 conflict spike:** verify it is not a retry storm or an availability
  calculation regression. Check booking conflict logs without logging patient
  identifiers.
- **Background job failure:** find `Pending booking expiry sweep failed` or
  `Data retention sweep failed` in the logs. Check database access and retry
  by restarting the API only after the cause is understood. A missed pending
  booking sweep leaves expired holds active until the job runs.
- **Collector down:** restore the collector or managed exporter first; the API
  continues to serve but observability is degraded.

Do not paste names, email addresses, phone numbers, notes or tokens into
tickets or alert annotations.

## Background jobs

- `ExpirePendingBookingsWorker` runs every minute and expires unconfirmed
  pending bookings. Success/failure is counted in
  `appointmed.background_jobs.runs`.
- `DataRetentionWorker` runs once at startup and then every 24 hours. It
  deletes expired refresh tokens and expired booking idempotency records and
  records success/failure in the same counter.

Both hosted services are disabled in the `Testing` environment.

## Backups

See `docs/deployment.md`. Schedule `scripts/backup.sh` with the deployment
environment and copy dumps off-host using an encrypted storage mechanism.
Alert on backup-job failure and review backup size daily. Rehearse restore
monthly and after any storage or database upgrade; record the backup file,
date, restore result and verifier in the clinic's operational log.

## Routine checks

- Caddy certificate renewal and DNS.
- Disk space for PostgreSQL, Caddy and backups.
- Secret rotation and removal of departed staff accounts and tokens.
- Dependency and secret scans in CI.
- Review unresolved background-job failures, audit anomalies and privacy
  request queue.

## Logging and privacy

Serilog redacts password-like and `[Pii]` fields, but do not add patient data
to new log statements. Correlation IDs may be shared with support; access
tokens, refresh tokens, passwords and patient records may not.
