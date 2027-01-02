# POPIA review

**Status:** draft for qualified legal review. This document is not legal
advice and does not by itself establish POPIA compliance.

## Processing overview

AppointMed processes the following categories of personal information:

| Category | Examples | Where it lives |
| --- | --- | --- |
| Account identity | Name, email address, phone number, password hash | `AspNetUsers` |
| Patient profile | Active flag and account relationship | `Customers` |
| Appointment data | Doctor, service, times, status, notes, price | `Bookings` |
| Health-related information | Appointment notes and the fact of a booked service | `Bookings` and audit trails |
| Consent and audit | Privacy notice version, consent time, access/change audit entries | `AspNetUsers`, `AuditLogs` |
| Authentication secrets | Hashed refresh tokens, reset tokens | `RefreshTokens` and Identity tables |
| Privacy requests | Request type, status, resolution | `PrivacyRequests` |
| Operational telemetry | Correlation ID, request path, status, latency, redacted logs | Serilog/monitoring backend |

Appointment information may reveal information concerning a person's health
and therefore requires POPIA's special-personal-information safeguards.

## Purpose and lawful basis

The intended purposes are account administration, appointment booking and
management, clinic care coordination, password reset email, security and
audit, and compliance with legal obligations. Consent is recorded at
registration with the notice version. Appointment processing also supports
the performance of the service and the clinic's legal obligations. Qualified
counsel must confirm the precise section 11 and section 32/33 basis for each
processing purpose before launch.

## Controls already implemented

- Consent version and timestamp are stored on registration and audited.
- Registration requires explicit consent and refuses requests without it.
- Access is role and permission checked, with ownership checks for patient
  data.
- Customer profile reads and changes are audited without logging every field
  value in application logs.
- Logs redact password and marked personal fields; correlation IDs support
  investigation.
- Passwords use ASP.NET Core Identity hashing; refresh tokens are stored as
  hashes.
- Production deployment requires HTTPS through a TLS reverse proxy, secret
  injection and strict CORS.
- `GET /api/privacy/export` provides the signed-in user's own account,
  customer, booking and request data and records an audit event.
- `POST /api/privacy/requests` records access and deletion requests; a user
  can see their own requests and an administrator with `privacy.manage` can
  resolve them.
- `DataRetentionWorker` removes expired refresh tokens and expired booking
  idempotency records during its daily sweep.
- Security headers, rate limiting, account lockout, token-family revocation
  on replay and a readiness check are in place.

## Launch conditions requiring legal and operational sign-off

| Item | Owner | Evidence required |
| --- | --- | --- |
| Register and appoint an Information Officer and deputy | Clinic | Appointment record and contact details in the notice |
| Approve and publish the privacy notice with real clinic contact details | Clinic + counsel | Approved notice matching the deployed notice version |
| Confirm lawful basis for health-related appointment information | Counsel | Written legal opinion |
| Put operator agreements in place with hosting, email, monitoring, backup and support providers | Clinic + counsel | Signed agreements and security schedules |
| Assess cross-border transfers and put transfer safeguards in place | Clinic + counsel | Documented transfer assessment |
| Approve retention periods for bookings, audit logs, backups and logs | Clinic + counsel | Signed retention schedule |
| Approve the deletion/anonymisation procedure, including legal holds | Clinic + counsel | Approved procedure and evidence of a test run |
| Confirm request handling timeframes and identity verification method | Clinic | Approved data-rights runbook |
| Approve and publicise the breach procedure and Regulator notification route | Clinic | Approved procedure with current contact details |
| Confirm whether a PAIA manual or other registration is required | Clinic + counsel | Legal advice on file |

## Known technical limits

- Deletion completion is an administrative workflow. Marking a request
  completed does not automatically erase or de-identify records. The approved
  operator procedure must be carried out before completion is recorded.
- Monitoring and log storage retention is controlled by the deployed
  monitoring backend and must be configured to match the approved schedule.
- Backups may contain data deleted from the live database until the backup
  retention period ends. Restore and deletion procedures must account for
  this.
- Appointment history is protected from hard deletion by database foreign
  keys. Any permitted erasure must use the approved de-identification method
  rather than dropping history.
