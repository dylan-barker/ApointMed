# AppointMed API documentation

The API is an ASP.NET Core 10 minimal API under `/api`. The development
OpenAPI document is served at `/openapi/v1.json` and Swagger UI at `/swagger`
when `ASPNETCORE_ENVIRONMENT=Development`. Swagger is intentionally not
enabled in staging or production.

## Conventions

- Use HTTPS in staging and production.
- Send JSON (`Content-Type: application/json`).
- Authenticate with `Authorization: Bearer <access token>`.
- Send `Idempotency-Key` on booking creation and reuse it when retrying the
  same request. Reusing a key for a different request returns `409`.
- Collection endpoints return a paged result with `items`, `page`,
  `pageSize` and `totalCount`. `pageSize` is capped at 100.
- Errors use RFC 7807 ProblemDetails with a stable `code` field and a message
  that does not expose internal exception details. Validation errors include
  an `errors` map.
- `X-Correlation-Id` is returned on every response; send one to join logs.
- Authentication endpoints have a stricter per-IP rate limit than the global
  endpoint limit.

## Authentication

Mobile/API clients:

| Method | Path | Purpose |
| --- | --- | --- |
| POST | `/api/auth/register` | Register a patient. Requires `privacyConsent: true`. |
| POST | `/api/auth/login` | Sign in and receive access/refresh tokens. |
| POST | `/api/auth/refresh` | Rotate a refresh token. Reuse of a used token revokes the token family. |
| POST | `/api/auth/logout` | Revoke the supplied refresh token family. |
| POST | `/api/auth/forgot-password` | Request a reset email without revealing whether the account exists. |
| POST | `/api/auth/reset-password` | Reset a password with a single-use expiring token. |
| GET | `/api/auth/me` | Signed-in identity, roles and permissions. |

Browser clients use the cookie-based endpoints:

| Method | Path | Purpose |
| --- | --- | --- |
| POST | `/api/auth/web/register` | Register with response cookies. |
| POST | `/api/auth/web/login` | Sign in with response cookies. |
| POST | `/api/auth/web/refresh` | Refresh using the HttpOnly cookie and CSRF header. |
| POST | `/api/auth/web/logout` | Logout with response cookies and CSRF header. |
| GET | `/api/auth/web/csrf` | Obtain a CSRF token. |

Refresh/CSRF cookies are HttpOnly, Secure and SameSite=Strict. Browser refresh
and logout requests send `X-CSRF-Token`. The web access token is kept in
memory, not browser storage.

## Privacy

| Method | Path | Purpose |
| --- | --- | --- |
| GET | `/api/privacy/export` | Signed-in user's own account, customer, booking and privacy-request data. |
| GET | `/api/privacy/requests` | Signed-in user's privacy requests. |
| POST | `/api/privacy/requests` | Submit `Access` or `Deletion` request: `{"type":"Access"}`. |
| GET | `/api/admin/privacy-requests` | Search/page requests. Requires `privacy.manage`. |
| PUT | `/api/admin/privacy-requests/{id}` | Mark a request `Completed` or `Rejected` with optional resolution. Requires `privacy.manage`. |

Only one open request of each type is allowed per user. The export response is
marked `Cache-Control: no-store`.

## Clinic and directory

| Method | Path | Purpose |
| --- | --- | --- |
| GET | `/api/clinic/time-zone` | Clinic IANA time zone. |
| GET/POST | `/api/specialties` | List/create specialties. |
| PUT | `/api/specialties/{id}` | Update a specialty. |
| GET/POST | `/api/doctors` | Search/create doctors. |
| GET/PUT | `/api/doctors/{id}` | View/update a doctor. |
| GET/POST | `/api/services` | Search/create services. |
| GET/PUT/DELETE | `/api/services/{id}` | View/update/deactivate a service. |
| GET/POST | `/api/resource-types` | List/create resource types. |
| PUT | `/api/resource-types/{id}` | Update a resource type. |
| GET/POST | `/api/resources` | Search/create resources. |
| GET/PUT | `/api/resources/{id}` | View/update a resource. |

## Availability and schedules

| Method | Path | Purpose |
| --- | --- | --- |
| GET | `/api/availability/dates` | List bookable clinic-local dates. |
| GET | `/api/availability/slots` | List bookable slots for a date. |
| GET/POST | `/api/doctors/{doctorId}/working-hours` | List/create working hours. |
| PUT/DELETE | `/api/doctors/{doctorId}/working-hours/{id}` | Update/deactivate working hours. |
| GET/POST | `/api/doctors/{doctorId}/schedule-exceptions` | List/create exceptions. |
| PUT/DELETE | `/api/doctors/{doctorId}/schedule-exceptions/{id}` | Update/delete exceptions. |
| GET/POST | `/api/doctors/{doctorId}/blocked-periods` | List/create blocked periods. |
| PUT/DELETE | `/api/doctors/{doctorId}/blocked-periods/{id}` | Update/deactivate blocked periods. |
| GET/POST | `/api/holidays` | List/create holidays. |
| PUT/DELETE | `/api/holidays/{id}` | Update/deactivate holidays. |

Schedule changes that would strand existing bookings are refused with
`schedule_change_affects_bookings` and list the affected appointments.

## Bookings

| Method | Path | Purpose |
| --- | --- | --- |
| POST | `/api/bookings` | Create a pending booking. Requires `Idempotency-Key`. |
| PUT | `/api/bookings/{id}` | Reschedule a pending or confirmed booking. |
| POST | `/api/bookings/{id}/cancel` | Cancel and release resource reservations. |
| POST | `/api/bookings/{id}/confirm` | Confirm a pending booking. |
| POST | `/api/bookings/{id}/complete` | Complete a confirmed booking. |
| POST | `/api/bookings/{id}/no-show` | Mark a confirmed booking as no-show. |
| GET | `/api/bookings`, `/upcoming`, `/past`, `/history` | List the caller's accessible bookings with filters. |
| GET | `/api/bookings/{id}` | View an accessible booking. |

Slot conflicts, patient overlap, expired bookings and invalid transitions
return `409` with a stable error code. Access is checked against ownership,
assigned doctor or staff permission.

## Administration

Requires the named permission (normally `users.manage`, `roles.manage`,
`bookings.manage`, `customers.manage`, `reports.read` or the relevant
domain permission).

| Method | Path | Purpose |
| --- | --- | --- |
| GET/POST | `/api/users` | Search/create user accounts. |
| GET/PUT | `/api/users/{id}` | View/update or deactivate a user. |
| GET | `/api/roles` | List roles and permissions. |
| PUT | `/api/roles/{id}/permissions` | Replace a role's permissions. |
| GET | `/api/permissions` | Permission catalogue. |
| GET/PUT | `/api/booking-policy` | View/change booking policy. |
| GET | `/api/admin/reports` | Aggregate reports by status, doctor, service, cancellation/no-show and utilisation. |

## Health

- `GET /health/live` and `GET /health` are liveness checks and do not touch
  the database.
- `GET /health/ready` checks the database and is the deployment readiness
  probe.
