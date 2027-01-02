# Security Policy

## Reporting a vulnerability

Please report suspected vulnerabilities privately through GitHub Security
Advisories for this repository: use **Security → Report a vulnerability** on
<https://github.com/dylan-barker/AppointMed>.

Do not open a public issue for an exploitable bug, exposed secret or anything
that could contain patient data. Include the affected commit or version, a
short description, reproduction steps and the expected impact.

This is a personal reference project maintained on a best-effort basis. There
is no hosted production service or guaranteed response time.

## Supported version

Only the current `main` branch is supported.

## Secrets and deployment

- Never commit `.env` files, connection strings, JWT signing keys, SMTP
  credentials, administrator passwords or generated backups.
- Use the tracked templates: `.env.example`, `deploy/env.example` and the
  environment variables documented in `README.md`.
- The CI workflow runs `scripts/scan-secrets.sh` with gitleaks over the full
  history and checks NuGet packages for known vulnerabilities.
- Production deployment guidance and required launch actions are in
  `docs/deployment.md`, `docs/launch-readiness.md` and
  `docs/security-review.md`.
