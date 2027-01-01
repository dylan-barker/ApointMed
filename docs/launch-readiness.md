# Launch readiness summary

This file lists engineering work completed for Phase 12 and the external
actions that must be completed by the clinic/operators before launch.

## Implemented in the repository

- Security headers, HSTS/HTTPS redirect outside Development/Testing, 1 MiB
  request body limit, strict CORS and production-only OpenAPI/Swagger policy.
- Readiness/liveness endpoints and database health check.
- OTLP metrics instrumentation, background-job counters, example collector,
  Prometheus configuration and alert rules.
- Privacy request table/API, self-service export, daily expiry cleanup and
  `privacy.manage` permission.
- Patient-facing privacy notice, privacy request screen, admin privacy-request
  queue screen and links from registration/account/profile.
- CI for .NET, Flutter, NuGet vulnerability scan and gitleaks; Dependabot
  configuration.
- Docker image, production Compose, Caddy TLS proxy, secret/env template,
  explicit migration mode, migration SQL review script, backup and restore
  rehearsal scripts.
- k6 slot-search and booking load-test scripts.
- Local smoke load-test results recorded in `docs/load-test-report.md`.
- OWASP review, POPIA review, retention policy, data-rights runbook, breach
  procedure, deployment, operations, support, acceptance and rollback docs.

## Required external actions before launch

- Qualified South African legal review of the privacy notice, lawful basis,
  retention schedule, operator agreements, cross-border safeguards and
  deletion procedure.
- Appoint and publish the Information Officer/deputy and support contacts.
- Replace all example domains and SMTP/provider credentials; configure DNS,
  TLS, secret storage and offsite encrypted backups.
- Run the load test against production-like data and tune indexes/limits;
  the repository includes the test harness, not a production capacity result.
- Exercise alert delivery to the chosen on-call receiver.
- Run the restore rehearsal against the real backup target, record evidence
  and schedule ongoing rehearsals.
- Complete clinic acceptance/pilot, fix pilot issues and obtain sign-off.
- Decide MFA/email-verification/bot-protection and edge rate-limiting
  requirements.
