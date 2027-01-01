# Release and rollback

## Before release

- CI is green for backend, Flutter, dependency scan and secret scan.
- The migration SQL was reviewed and a current backup was validated.
- The security review residual items and privacy launch conditions have
  owners and decisions.
- Staging acceptance is complete and clinic sign-off is recorded.
- Monitoring, alert delivery, on-call contacts and the support channel are
  ready.

## Release steps

1. Tag the reviewed source/image revision.
2. Take and offsite-copy a backup.
3. Apply migrations explicitly with the reviewed procedure.
4. Deploy the API and proxy; verify `/health/ready` and the public TLS
   endpoint.
5. Run smoke checks: registration/login, doctor/service listing, slot search,
   one booking/cancel, one privacy notice/request, one admin report.
6. Watch error rate, latency, 409s and background-job metrics for the
   observation window.

## Rollback

1. Stop the rollout and announce the decision.
2. If the previous image is still compatible with the schema, redeploy that
   image and verify readiness. Additive migrations (for example the privacy
   requests table) are usually backward compatible; confirm for each release.
3. If the migration is not backward compatible, restore the pre-release
   backup into a new database, verify it, switch the connection string and
   restart the API. Do not overwrite the live database without a fresh
   verified backup.
4. Re-run smoke checks and alert observation.
5. Record the incident, data impact, migration/restore actions and follow-up
   tasks.

Never roll back by deleting a database volume. Preserve backups and audit
records according to the approved retention and breach procedures.
