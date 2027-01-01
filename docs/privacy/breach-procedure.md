# Personal information breach procedure

**Draft for clinic approval and legal review.** This procedure covers a
compromise of the confidentiality, integrity or availability of personal
information, including accidental disclosure, stolen credentials, database
exposure, ransomware, lost backups and unauthorised administrator access.

## Roles

- **Incident lead:** the clinic's Information Officer or delegate.
- **Technical lead:** the person responsible for the API, database, hosting
  and monitoring.
- **Communications lead:** clinic management and, where instructed, legal
  counsel.
- **Deputy:** a named alternate for every role, recorded with current contact
  details before launch.

## Detection and reporting

Any staff member, patient or supplier who suspects a breach must report it
immediately to the incident lead. Do not send patient data in the report.
Record the time, reporter, observed symptom, affected system and any
correlation ID. Monitoring alerts in `docs/operations.md` are a detection
source, not the only one.

## Immediate response

1. **Contain:** isolate affected hosts or accounts, block abusive sources,
   disable compromised administrators, revoke sessions and rotate JWT, SMTP,
   database and deployment secrets as appropriate. Preserve evidence before
   destructive changes.
2. **Assess:** identify the data categories, number of people affected,
   timeframe, whether health-related information was involved, and whether
   the data was encrypted or otherwise made unavailable.
3. **Notify internally:** inform the incident lead, clinic management and
   legal counsel. Record every decision with timestamps.
4. **Notify externally (legal check):** POPIA requires notification to the
   Information Regulator and, in the circumstances required by section 22,
   to affected data subjects as soon as reasonably possible. Legal counsel
   must approve the content, recipient list and timing. Do not delay
   containment to draft the notice.
5. **Remediate:** patch the cause, restore from a verified backup if needed,
   verify access controls and monitor for recurrence.
6. **Close and review:** record root cause, impact, actions, lessons learned
   and the backup/restore evidence used. Update this procedure and the
   retention/security documentation.

## Technical containment checklist

- Revoke all refresh tokens for affected users and invalidate active
  administrator sessions.
- Rotate `Jwt:SigningKey`, database credentials, SMTP credentials and the
  reverse-proxy/deployment credentials.
- Remove exposed secrets from the deployment environment and secret store.
- Restrict database and host network access; confirm no public port exposes
  PostgreSQL.
- Preserve relevant Serilog/collector records and database audit entries.
- If restoration is needed, use `scripts/restore-rehearsal.sh` to validate the
  backup and follow the restore section in `docs/deployment.md`.

## Post-incident

The incident lead records the final report and notification evidence in the
clinic's compliance register. Legal counsel confirms whether additional
notification or record-keeping is required.
