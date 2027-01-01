# Acceptance, pilot and sign-off

This checklist is the Phase 12 launch gate. It requires clinic staff and
qualified legal review; it cannot be completed by automated tests alone.

## Acceptance scenarios

| Area | Scenario | Evidence |
| --- | --- | --- |
| Registration | Patient registers with consent; notice is readable and version matches deployment | Screenshot/record |
| Sign-in | Wrong password, lockout, forgot/reset password and session expiry behave as described | Test record |
| Booking | Patient finds a slot, books, doctor confirms, patient cancels; 409 shows fresh slots | Recorded run on real device/browser |
| Concurrency | Two users attempt the same capacity-one slot; exactly one succeeds | Production-like staging run |
| Administration | Administrator creates doctor, service, resource, working hours and booking policy | Clinic sign-off |
| Reports | Totals match seeded/known data | Clinic sign-off |
| Web | Sign-in, booking, refresh and logout work in supported browsers; no tokens in browser storage | Browser run |
| Accessibility | Screen reader labels, text scaling, contrast and keyboard paths checked | Checklist |
| Privacy | User reads notice, requests access/deletion; staff completes one request | Dated request record |
| Security | HTTPS, headers, CORS, locked database port, secret handling and alert delivery verified | Ops checklist |
| Backup | Restore rehearsal succeeds and verification counts match | Date, backup file, operator |
| Monitoring | Test 5xx, latency and failed-job alerts reach the on-call receiver | Alert receipt |

## Pilot

1. Run staging with representative clinic staff and a small invited patient
   group.
2. Record issues with severity and owner; do not put patient data in tickets.
3. Fix blocker/high issues and re-run the affected acceptance scenarios.
4. Confirm the clinic's Information Officer, support contacts, incident
   contacts, retention schedule and legal review are complete.
5. Obtain written clinic sign-off and record the approved release revision.

## Release gate

Do not release until the security review residual items, privacy launch
conditions, backup rehearsal and pilot blockers are signed off. The release
steps and rollback plan are in `docs/release-and-rollback.md`.

## Launch report template

- Release revision/date:
- Environment and approvers:
- Automated tests and scan results:
- Load-test results (RPS, p95, error rate, conflicts):
- Restore rehearsal result:
- Alert delivery evidence:
- Pilot issues and resolutions:
- Accepted residual risks:
- Clinic sign-off:
