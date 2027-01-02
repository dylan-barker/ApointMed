# AppointMed Implementation Plan

ASP.NET Core 10, PostgreSQL 18 and Flutter. Based on the updated architecture.md, backend.md and frontend.md, 30 December 2026.

## How to use this plan

Work through the steps in order. Each phase ends with a check that must pass before the next one starts. Steps within a phase can often be split between backend and mobile developers once the API contract for that phase is agreed.

**Release 1** is phases 0 to 8 and 11: sign-in, profiles, doctors, services, availability and booking, on mobile, tablet and desktop. **Release 2** is phases 9 and 10: extended administration and reporting. Phase 12 hardens and launches, and applies to each release.

**Assumptions:** one clinic, no online payments, no SMS or push notifications, English only. Email is used for password reset.

## Decisions already made

| Area | Decision |
| --- | --- |
| Database | PostgreSQL 18 with Npgsql EF Core provider 10.x. PostgreSQL 19 is very new, so move to it later |
| Request handling | Small in-house handler interfaces, no MediatR |
| Booking flow | Patient submits (Pending), doctor or administrator confirms |
| Slot blocking | Pending and Confirmed block the slot. Unconfirmed Pending expires |
| Double booking | Row locks plus PostgreSQL exclusion constraints |
| Platforms | Mobile and tablet (Android and iOS) and desktop (web browser), all in Release 1 |

## Settle before Phase 2

These have suggested defaults so work is not blocked.

| Question | Default |
| --- | --- |
| Pending hold time | 24 hours, or until 2 hours before the appointment if sooner |
| Latest patient cancellation | 24 hours before the start |
| Booking window | From 2 hours to 60 days ahead |
| Slot interval | 15 minutes |
| Clinic time zone | Africa/Johannesburg, configurable |
| Rescheduling a Confirmed booking | Returns to Pending |
| Who can self-register | Patients only. Staff accounts are created by an administrator |

## Phase 0: Foundations

1. Create the repository with the layout in architecture.md, plus .gitignore, .editorconfig and README.
2. Create the solution, AppointMed.Api and AppointMed.Tests. Pin the .NET SDK in global.json and package versions in Directory.Packages.props.
3. Add docker-compose with PostgreSQL 18 and a local mail catcher. Keep secrets in an ignored .env file and provide .env.example.
4. Create the Flutter project with the folder structure and dev, staging and production configuration.
5. Set up CI: restore, build, format check, analyse and test for both projects.
6. Record the decisions above as short notes in docs/architecture.

**Done when:** a fresh clone builds, the database starts and CI is green.

## Phase 1: Backend skeleton

7. Add endpoint discovery, so each slice registers its own endpoint.
8. Define the request handler interface and a validation filter using FluentValidation.
9. Add global exception handling that returns ProblemDetails with a stable error code and no internal details.
10. Add Serilog, correlation ID middleware and redaction of patient data.
11. Add OpenAPI with Swagger UI, health checks, CORS and rate limiting.
12. Add pagination, sorting and result types in Common, with a maximum page size.
13. Set up the integration test harness with Testcontainers for PostgreSQL.
14. Add architecture tests that stop one feature depending on another’s internals.

**Done when:** a sample endpoint returns validated responses and errors, covered by an integration test.

## Phase 2: Domain and database

15. Draw the ERD and review it before writing migrations. Start from the diagram below.
16. Create entities and enums: booking status, cancellation reason and roles.
17. Put the status transition rules in one place on the Booking entity and unit test every allowed and forbidden pair.
18. Write Fluent API configurations: keys, delete behaviour, indexes, check constraints and audit fields. Deactivate records instead of deleting those with history.
19. Map timestamps to timestamptz, store time zones as IANA names and use xmin as the concurrency token.
20. Write the first migration, including the btree\_gist extension and the exclusion constraints.
21. Seed roles, permissions and development data. Create the first administrator from environment variables.
22. Test each constraint directly against a real database.

```mermaid
erDiagram
  USER ||--o| CUSTOMER : is
  USER ||--o| DOCTOR : is
  CUSTOMER ||--o{ BOOKING : makes
  DOCTOR ||--o{ BOOKING : attends
  SERVICE ||--o{ BOOKING : defines
  DOCTOR }o--o{ SERVICE : offers
  DOCTOR }o--o{ SPECIALTY : has
  DOCTOR ||--o{ WORKING_HOURS : works
  DOCTOR ||--o{ SCHEDULE_EXCEPTION : overrides
  DOCTOR ||--o{ BLOCKED_PERIOD : blocks
  SERVICE }o--o{ RESOURCE_TYPE : requires
  RESOURCE_TYPE ||--o{ RESOURCE : groups
  BOOKING ||--o{ BOOKING_RESOURCE : reserves
  RESOURCE ||--o{ BOOKING_RESOURCE : allocated
```

Supporting tables: Holiday, BookingPolicy, RefreshToken, IdempotencyRecord and AuditLog. Booking stores its start, end, status, notes and price at the time of booking. A booking also records its doctor capacity unit, and each resource reservation records its resource capacity unit.

**Done when:** migrations apply to an empty database and overlapping active bookings are rejected by the database itself.

## Phase 3: Authentication and authorization

23. Configure ASP.NET Core Identity with password rules and account lockout.
24. Build Register (with privacy consent) and Login.
25. Issue short-lived JWT access tokens and hashed refresh tokens with rotation. Revoke the whole token family if a used token is replayed.
26. Build Logout, ForgotPassword and ResetPassword, with an email sender interface and single-use expiring tokens.
27. Define role and permission policies, plus ownership checks for patients and doctors.
28. Add stricter rate limits to authentication endpoints and log authentication events.
29. Test expiry, rotation, replay, lockout and cross-user access.

**Done when:** no protected endpoint can be reached with the wrong role or for another person’s data.

## Phase 4: Profiles, doctors, services and resources

30. Build create, view, update and search for customer profiles, returning only the fields each role needs.
31. Build doctor creation, update, search and specialties.
32. Build services with duration, price, required resource types and doctor links.
33. Build resources and resource types with capacity.
34. Audit access to and changes of patient data.
35. Test validation, authorization and pagination for each slice.

**Done when:** an administrator can set up a doctor who offers a service that needs a room.

## Phase 5: Availability

36. Build working hours, holidays, schedule exceptions and blocked periods.
37. Reject or flag schedule changes that would strand existing bookings, and list the affected appointments for staff.
38. Write one availability calculator: working hours, then exceptions and holidays, minus blocks and active bookings, then duration, resources, capacity and booking policy.
39. Convert between clinic local time and UTC in that calculator only.
40. Expose available dates and available slots, with a limit on the date range.
41. Unit test edge cases: back-to-back bookings, breaks, midnight, capacity above one, the policy window and a daylight saving time zone.

**Done when:** the calculator returns only bookable slots for all test scenarios.

## Phase 6: Booking

CreateBooking runs as one transaction:

1. Check the idempotency key.
2. Lock the patient row, the doctor row, then resource rows by ascending ID.
3. Expire stale Pending bookings that clash with the request.
4. Rerun the availability calculator and the patient overlap check.
5. Choose free capacity units, insert the booking and its reservations, and save the idempotency result.
6. Commit. An exclusion violation returns 409, and deadlocks are retried.

The steps continue:

42. Build CreateBooking as above.
43. Build UpdateBooking (reschedule) with the same locking, excluding the booking’s own slot from the overlap check.
44. Build Cancel, Confirm, Complete and MarkNoShow, enforcing transitions, ownership and timing rules. Cancelling releases the resource reservations.
45. Add the background job that expires unconfirmed Pending bookings.
46. Build get by ID, list, upcoming, past and history, with filters by doctor, patient, status and date.
47. Log booking events and conflicts without patient details.
48. Test concurrency: many parallel requests for one slot give exactly one success. Repeat with capacity three, a shared room, two overlapping durations and a repeated idempotency key.
49. Run the concurrency tests repeatedly in CI to catch intermittent failures.

**Done when:** every concurrency test passes consistently and no failure leaves partial records.

## Phase 7: Flutter foundation and sign-in

50. Add Riverpod, GoRouter, Dio, Freezed, json\_serializable and secure storage.
51. Build the design.md theme (light and dark), the responsive shell for three window sizes, reusable buttons and inputs, and loading, empty and error states.
52. Build the Dio client: base URL, token interceptor, a single shared refresh when several requests fail at once, ProblemDetails mapping and development-only redacted logging.
53. Agree the API contract from OpenAPI and create the request and response models.
54. Build register, login, logout, forgot and reset password, with the reset link opening the app.
55. Add role-based routing and route guards.
56. Test repositories, providers and the refresh behaviour.

**Done when:** each role signs in on Android and iOS and lands on its own home screen.

## Phase 8: Patient and doctor app (completes Release 1)

57. Build the patient profile screens.
58. Build doctor list, doctor details and service selection.
59. Build date and time slot selectors, showing clinic time clearly.
60. Build review and submit. Refresh slots first, disable the button while sending and reuse the idempotency key on retry.
61. Handle 409 by explaining that the slot was taken and showing fresh slots.
62. Build appointment lists, details, status badges, reschedule and cancel.
63. Build the doctor’s schedule with confirm, complete and no-show actions.
64. Build the minimum administrator screens to set up doctors, services, resources and working hours, and to manage bookings.
65. Add widget tests and an end-to-end booking, cancellation and conflict test.
66. Check text scaling, screen reader labels, contrast, and phone and tablet layouts in both orientations.

**Done when:** a patient can book, a doctor can confirm, and both see the correct status on real devices.

## Phase 9: Extended administration (Release 2)

67. Build user, role and permission management, preventing removal of the last administrator.
68. Build booking policy configuration with validation and an audit trail.
69. Build the remaining screens for holidays, blocked periods and schedule exceptions.
70. Test that every administrative action is refused to other roles.

**Done when:** routine clinic configuration needs no developer.

## Phase 10: Reports (Release 2)

71. Agree the reports: bookings by status, doctor and service, cancellation and no-show rates, and utilisation.
72. Build them as read-only projections with date filters, using aggregate figures without patient details.
73. Build the report screens and test the figures against seeded data.

**Done when:** totals match the seeded data.

## Phase 11: Desktop web (Release 1, after Phase 8)

74. Add HttpOnly, Secure, SameSite refresh cookies, CSRF protection and strict CORS for web.
75. Keep the web access token in memory, build the desktop layouts in design.md with keyboard and mouse support, and test the main flows in current browsers.

**Done when:** sign-in and booking work at desktop, tablet and mobile widths, with no tokens in browser storage.

## Phase 12: Hardening and launch

76. Review security against the OWASP API Security Top 10 and scan dependencies and secrets.
77. Complete the privacy work: POPIA review, privacy notice, retention, data access and deletion requests, and breach procedure. Get qualified legal advice.
78. Load test slot search and booking, then tune queries and indexes.
79. Add monitoring and alerts for errors, latency, conflicts and failed background jobs.
80. Set up staging and production, TLS, secret storage and reviewed migration scripts.
81. Configure backups and rehearse a restore.
82. Write API, deployment and support documentation.
83. Run acceptance testing with clinic staff, pilot with a small group, then release with a rollback plan.

**Done when:** a restore has been rehearsed, the pilot issues are fixed and the clinic signs off.

## Main risks

| Risk | Response |
| --- | --- |
| Locking or constraints behave differently under load | Test against real PostgreSQL from Phase 2 |
| Time zone errors | One conversion point and dedicated tests |
| Schedule changes clash with bookings | Step 37, with staff resolving each case |
| Patients miss that Pending is not confirmed | Clear wording on the receipt and in lists |
| Scope grows before Release 1 | Hold extras for Release 2 |
