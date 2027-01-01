# Support

## Contact and escalation

Support contacts and the clinic Information Officer must be filled in before
launch. Keep a primary and deputy contact for:

- application/API incidents,
- clinic operations and appointment conflicts,
- privacy requests and breaches,
- hosting, database, SMTP and monitoring providers.

Escalate suspected data breaches immediately using
`docs/privacy/breach-procedure.md`. Never include patient details, access
tokens, passwords or full request bodies in a support ticket or chat.

## First checks

1. Record the time, user role (not name), action and correlation ID.
2. Check `GET /health/live` and `GET /health/ready`.
3. Check the latest deployment and recent alerts.
4. For booking conflicts, ask for the error code and time; do not ask for
   medical notes. Staff can inspect the booking using the authenticated
   application.
5. For authentication failures, confirm the error code (`invalid_credentials`,
   `account_locked`, `rate_limit_exceeded`) and whether the account is active.
   Never ask a user to send their password or token.
6. For browser issues, confirm the exact frontend origin, cookies, CSRF header
   and that the API domain certificate is valid.

## Common issues

| Symptom | Check |
| --- | --- |
| API 503 on `/health/ready` | PostgreSQL health, connection string, disk, pending migration |
| All users suddenly 401 | JWT signing key rotation/issuer/audience mismatch or user deactivation |
| 429 on login | Authentication rate limit or lockout; wait for the window or investigate an attack |
| Booking 409 `slot_unavailable` | Another patient or expiry/authorization won the slot; show fresh slots |
| Booking 409 `schedule_change_affects_bookings` | Staff must resolve affected appointments |
| Password reset email missing | SMTP credentials, SPF/DKIM, reset link configuration, check sender logs without patient data |
| Monitoring missing | Collector endpoint and `OTLP_ENDPOINT`; alerts are not a substitute for health checks |
| Privacy request stuck | Administrator `privacy.manage` queue and the data-rights runbook |

## Maintenance windows

Use the release/rollback checklist. Apply migrations explicitly with a
verified backup. Announce planned downtime to clinic staff and keep a
read-only incident channel available.
