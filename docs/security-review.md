# Security review

**Scope:** AppointMed API, Flutter clients, deployment artifacts and repository
secrets. **Date:** 2027-01-01. The review maps the implementation to the OWASP
API Security Top 10 (2023). It is an engineering review, not a penetration
test or legal opinion.

## Scan results

- `pwsh scripts/check-vulnerable-packages.ps1` reported no known vulnerable
  NuGet packages for the solution (direct and transitive dependencies).
- Gitleaks scanned the committed history and the current non-ignored working
  tree with default rules and the project allowlist: no leaks found.
- CI runs the dependency check and gitleaks on pushes and pull requests, and
  Dependabot checks NuGet, pub, Docker and GitHub Actions weekly.
- The Docker base images and the reverse-proxy image should be pinned to
  reviewed digests before production launch; Dependabot keeps the declared
  versions current.

## OWASP API Top 10 assessment

| Risk | Current controls | Residual work before launch |
| --- | --- | --- |
| API1: Broken Object Level Authorization | Booking access checks ownership/assigned doctor; customer profile access checks owner or permission; privacy export only returns the signed-in subject; privacy requests are scoped by subject in handlers; integration tests cover cross-user denials | Run a dedicated authorization test pass against the deployed staging environment |
| API2: Broken Authentication | ASP.NET Core Identity password rules and lockout; short-lived JWT; hashed refresh tokens with rotation, replay family revocation and logout revocation; strict auth rate limit; production requires a configured signing key | No MFA for administrators, no email verification, and no account-recovery identity proofing beyond the reset link. Decide with the clinic whether these are launch risks |
| API3: Broken Object Property Level Authorization | Explicit response records; customer responses hide administrative fields from non-administrators; request records bind only declared properties; no arbitrary entity exposure | Recheck new endpoints during PR review; keep DTOs explicit |
| API4: Unrestricted Resource Consumption | Page size capped at 100; global and authentication fixed-window rate limits; 1 MiB request body limit; booking idempotency and database constraints; load-test scripts | Rate limits are per API instance/in-memory; confirm capacity and consider a shared limiter at the edge. Run the load test on production-like data and tune indexes |
| API5: Broken Function Level Authorization | Permission claims drive policies; role/permission administration; privacy administration uses `privacy.manage`; ownership and role tests exist | Ensure the deployed administrator role seed is correct and removed staff lose sessions |
| API6: Unrestricted Access to Sensitive Business Flows | Booking slot locking and exclusion constraints; patient overlap checks; idempotency keys; ownership on cancel/reschedule; rate limiting | No CAPTCHA/bot controls and no per-user booking throttle beyond the global limiter. Decide whether clinic partners need one |
| API7: Server-Side Request Forgery | The API does not fetch user-supplied URLs; SMTP and observability endpoints come from trusted configuration | Keep all new outbound integrations on an allowlist; do not add arbitrary URL fetching |
| API8: Security Misconfiguration | Security headers (nosniff, frame deny, referrer policy, permissions policy, CSP outside Development); HSTS and HTTPS redirection outside Development/Testing; strict CORS methods/headers/origins; Swagger only in Development; production secrets required by Compose; non-root API image | Validate the TLS/proxy configuration, host filtering and certificate renewal on staging; pin container images; restrict database network exposure |
| API9: Improper Inventory Management | OpenAPI and Swagger are development-only; endpoint discovery is explicit; deployment and API docs are in the repository | Publish the production API inventory and define who approves new endpoints/versions |
| API10: Unsafe Consumption of Third-Party APIs | No user-facing third-party data fetch; SMTP is isolated behind `IEmailSender`; dependencies scanned and Dependabot enabled | Review SMTP, monitoring and hosting suppliers' security terms and incident contacts |

## Other findings

- Role and permission claims are embedded in access tokens. Deactivating a
  user is checked against the database on every authenticated request, but a
  role/permission change does not immediately invalidate an existing access
  token until it expires (maximum 15 minutes by default). This is documented
  as an accepted short-lived-token risk; use session revocation where
  immediate removal is required.
- Correlation IDs and IP addresses are logged for operations. Do not add
  patient identifiers to log messages; the existing redaction policy is not
  a substitute for disciplined log statements.
- The privacy workflow records requests but does not automatically delete an
  account. Operators must follow `docs/privacy/data-rights-runbook.md` before
  marking a deletion request complete.
- The clinic must arrange external vulnerability management, a WAF/edge
  protection decision, backup encryption/offsite storage and an incident
  exercise before launch.
