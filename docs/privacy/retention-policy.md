# Retention schedule

**Draft for legal approval.** The periods marked "counsel to confirm" require
qualified legal input before launch. The code currently enforces only the
rules explicitly marked as automated.

| Data | Current behaviour | Proposed rule / action |
| --- | --- | --- |
| Active account, profile and consent record | Kept while the account exists; deactivation is used instead of hard deletion | Retain until closure plus the period advised by counsel |
| Appointments and related history | `ON DELETE RESTRICT` relations prevent hard deletion; history is kept | Retain for the healthcare and tax/legal periods advised by counsel |
| Audit logs (`AuditLogs`) | Not automatically deleted | Retain for the security/legal period advised by counsel; no automated purge until approved |
| Privacy requests and resolutions | Kept as compliance records | Retain for the period of accountability advised by counsel |
| Refresh tokens | `DataRetentionWorker` deletes rows with `ExpiresAtUtc <= now` on its daily sweep | Automated; normally at most ~24 hours after expiry |
| Booking idempotency records | Records receive a 24-hour lifetime; the daily worker deletes rows with `ExpiresAtUtc <= now` | Automated; normally at most ~24 hours after expiry |
| Password-reset tokens | Single-use/expiring Identity tokens; unused rows are currently not bulk-cleaned | Add an approved cleanup rule if counsel confirms it |
| Backups | Dumps contain all live tables at the time of the dump | Set backup retention (for example 30 days) and an offsite copy; remove expired backups securely |
| Application/monitoring logs | Serilog output; redaction policy applied; collector retention is external | Configure monitoring retention to the shortest useful period; never log patient details |

The retention worker runs once on startup and then every 24 hours when the
hosted service is enabled (it is disabled in the automated test environment).
It does not anonymise accounts or delete booking history.

Deletion requests are assessed under the approved data-rights procedure before
any data is erased or de-identified. Backups and logs must be included in the
assessment where the request covers them.
