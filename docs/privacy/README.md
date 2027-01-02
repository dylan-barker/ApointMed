# Privacy documentation

This directory contains the operational privacy documents for AppointMed. They
are drafts for review by qualified South African legal counsel before launch.

- `popia-review.md` – POPIA gap assessment and launch conditions.
- `retention-policy.md` – retention schedule and the automated cleanup rules.
- `data-rights-runbook.md` – how to handle access and deletion requests.
- `breach-procedure.md` – detection, containment and notification procedure.

The patient-facing notice is
[`frontend/appointmed_flutter/assets/privacy-notice.txt`](../../frontend/appointmed_flutter/assets/privacy-notice.txt).
Its version must match `Privacy:NoticeVersion` (configured in
`appsettings.json` and the deployment environment) and the version recorded on
new registrations.
