Project: ApointMed – Doctor Appointment Booking API (ASP.NET Core)

Act as a Senior .NET Software Architect and Senior ASP.NET Core Backend Developer.

I want you to build a professional, production-ready backend API for ApointMed, a doctor appointment booking application.

The backend must be developed using ASP.NET Core Web API, Vertical Slice Architecture, Entity Framework Core, and PostgreSQL.

The system must be scalable, maintainable, secure, testable, and designed using modern .NET best practices.

1. Architecture

Use Vertical Slice Architecture.

Organize the application around business features and use cases instead of traditional technical-layer-based architecture.

Each feature should contain everything required for its particular use case.

Follow the folder structure in architecture.md, which is the single source of truth for project layout (backend/ApointMed.Api and tests/ApointMed.Tests).

Each vertical slice should contain its own:

Request.
Response.
Handler.
Validator.
Endpoint.

Only introduce shared abstractions when they genuinely provide value.

Avoid creating unnecessary generic repositories or service layers.

2. Technology stack

Use the following technologies:

ASP.NET Core Web API (.NET 10 LTS).
Entity Framework Core.
PostgreSQL 18.
Npgsql.EntityFrameworkCore.PostgreSQL 10.x.
ASP.NET Core Identity.
JWT authentication.
Role-based authorization.
FluentValidation.
Small in-house request handler interfaces (no MediatR, to avoid commercial licensing).
Built-in ASP.NET Core OpenAPI with Swagger UI.
Serilog for structured logging.
xUnit for testing.
Testcontainers where appropriate for integration testing.

Use asynchronous operations throughout the application.

Use dependency injection and the built-in ASP.NET Core hosting model.

3. Core business features
A. Booking management

This is the heart of ApointMed.

Implement the following use cases:

Patients submit a booking, which starts as Pending. A doctor or administrator confirms it.

Create booking.
Update booking.
Cancel booking.
Confirm booking.
Complete booking.
Mark booking as no-show.
Expire unconfirmed Pending bookings after a configurable hold time (set to Cancelled with reason Expired).
Retrieve booking by ID.
Retrieve booking history.
Retrieve upcoming bookings.
Retrieve past bookings.
Retrieve bookings by doctor.
Retrieve bookings by patient.
Filter bookings by status.
Paginate booking results.

Booking statuses:

Pending.
Confirmed.
Cancelled.
Completed.
NoShow.

Implement clear booking status transition rules.

For example:

Pending → Confirmed.
Pending → Cancelled.
Confirmed → Cancelled.
Confirmed → Completed.
Confirmed → NoShow.

Prevent invalid status transitions.

Pending and Confirmed bookings both block their slot.

Do not allow patients to modify or cancel bookings belonging to other patients.

Ensure doctors can only manage appointments they are authorized to access.

B. Availability management

Implement:

Retrieve available dates.
Retrieve available time slots.
Manage doctor working hours.
Manage holidays.
Manage schedule exceptions (one-off changes to working hours on a specific date).
Manage blocked periods.
Manage resource availability.
Manage appointment capacity.

Availability must consider:

Doctor working hours.
Doctor holidays.
Blocked periods.
Existing bookings.
Appointment duration.
Service requirements.
Resource capacity.
Booking policies.

Each service defines a duration and the resource types it requires. Each resource has a capacity. A doctor takes one patient per time slot unless configured otherwise.

Create a centralized availability calculation mechanism.

Avoid duplicating availability logic across different endpoints.

The API must return only valid bookable time slots.

C. Customer management

Implement:

Create customer profile.
Retrieve customer profile.
Update customer profile.
Retrieve customer contact information.
Retrieve customer booking history.
Search customers.
Paginate customer results.

Ensure sensitive customer information is protected through authorization.

D. Doctor and resource management

Implement:

Create doctor.
Update doctor.
Retrieve doctor.
Search doctors.
Manage doctor specialties.
Manage doctor working hours.
Manage doctor availability.
Manage doctor resources.

Allow the system to support multiple doctors and bookable resources.

E. Service management

Implement:

Create service.
Update service.
Delete or deactivate service.
Retrieve services.
Configure service duration.
Configure service pricing.
Configure service requirements.
Associate services with doctors.

Support different appointment durations for different services.

F. Administration

Implement:

User management.
Role management.
Permission management.
Booking policy configuration.
Resource management.
Service management.
Holiday management.
Working-hour management.
Blocked-period management.
Reports and analytics.

Support these roles:

Patient.
Doctor.
Administrator.

Enforce authorization on the backend using ASP.NET Core authorization policies.

4. Preventing double bookings

This is one of the most important requirements.

The backend must guarantee that two patients cannot successfully book the same unavailable appointment slot.

Do not rely on frontend validation or a simple availability check.

Implement concurrency-safe booking creation and rescheduling.

Requirements:

Perform availability validation on the server.
Run each booking write in one PostgreSQL transaction.
Lock the doctor row, then resource rows in ascending ID order, using SELECT ... FOR UPDATE.
Check for overlaps after the locks are held.
Enforce overlap prevention in the database with exclusion constraints (btree_gist, tstzrange with [) bounds) on active bookings.
If capacity is greater than one, assign each booking a numbered capacity unit and include the unit in the exclusion constraint.
Retry deadlocks (40P01) and serialization failures (40001) a limited number of times.
Return HTTP 409 Conflict for exclusion violations (23P01) and unavailable slots.
Require an Idempotency-Key header on booking creation so retries do not create duplicates.
Prevent a patient from holding two overlapping bookings.
Ensure a failed transaction leaves no partial records.

The system must correctly handle simultaneous requests from multiple users.

Explain the chosen concurrency strategy and why it prevents double bookings.

5. Entity Framework Core

Use EF Core for all database operations.

Use PostgreSQL as the database provider through Npgsql.EntityFrameworkCore.PostgreSQL.

Create a properly structured DbContext.

Use Fluent API configurations instead of placing complex configuration logic inside entity classes.

Requirements:

Configure PostgreSQL connection strings through configuration.
Configure EF Core using UseNpgsql().
Use migrations to manage database changes (including the btree_gist extension and exclusion constraints).
Define primary keys and foreign keys.
Configure entity relationships.
Create appropriate database indexes.
Configure unique constraints.
Configure delete behaviors.
Implement audit fields.
Implement concurrency handling using the xmin system column.
Store instants as timestamptz in UTC and time zones as IANA identifiers.

Use migrations to manage database schema changes.

Avoid loading unnecessary data.

Use AsNoTracking for read-only queries.

Use projections to DTOs.

Avoid N+1 query problems.

Use pagination for large datasets.

Use database transactions where appropriate.

Use PostgreSQL data types, indexing and transaction behavior.

6. Database design

Design a normalized relational database using PostgreSQL.

A booking should contain information such as:

Id.
CustomerId.
DoctorId.
ServiceId.
StartDateTimeUtc.
EndDateTimeUtc.
Status.
Notes.
CreatedAtUtc.
UpdatedAtUtc.

A booking must be associated with the relevant doctor, customer, and service.

Use UTC for timestamps stored in the database.

Handle doctor and clinic time zones correctly when calculating available slots and displaying appointment times.

Consider database-level constraints and indexes when designing the schema.

Provide an ERD or Mermaid entity relationship diagram before implementation.

7. API design

Use RESTful API conventions.

Example endpoints:

http
POST   /api/bookings
PUT    /api/bookings/{id}
POST   /api/bookings/{id}/cancel
POST   /api/bookings/{id}/confirm
POST   /api/bookings/{id}/complete
POST   /api/bookings/{id}/no-show
GET    /api/bookings/{id}
GET    /api/bookings
GET    /api/bookings/history

GET    /api/availability/dates
GET    /api/availability/slots
GET    /api/availability/working-hours

GET    /api/customers/{id}
PUT    /api/customers/{id}

GET    /api/doctors
GET    /api/doctors/{id}

GET    /api/services
POST   /api/services
PUT    /api/services/{id}

POST   /api/auth/forgot-password
POST   /api/auth/reset-password
POST   /api/doctors
PUT    /api/doctors/{id}

CRUD   /api/admin/holidays
CRUD   /api/admin/blocked-periods
CRUD   /api/admin/resources
CRUD   /api/admin/booking-policies
GET    /api/admin/roles

GET    /api/admin/reports
GET    /api/admin/users


Use:

Appropriate HTTP methods.
Correct HTTP status codes.
Consistent response structures.
Request validation.
Pagination.
Filtering.
Sorting.

Use ProblemDetails for standardized API errors.

8. Authentication and security

Implement:

ASP.NET Core Identity.
JWT authentication.
Refresh tokens.
Secure password hashing.
Role-based authorization.
Policy-based authorization.
Token expiration.
Refresh token rotation and revocation.
Forgot and reset password with single-use, expiring tokens, sent through an email sender abstraction. Do not reveal whether an account exists.
For web clients, issue refresh tokens in HttpOnly, Secure, SameSite cookies with CSRF protection.
Privacy (POPIA if operating in South Africa): record consent, audit access to patient data and define data retention.
Input validation.
Rate limiting where appropriate.

Never expose sensitive patient information unnecessarily.

Never store passwords in plain text.

Do not hardcode secrets in appsettings.json.

Use environment variables or a secure secrets provider.

Ensure every protected endpoint checks the authenticated user's permissions and ownership.

9. Validation and error handling

Use FluentValidation for request validation.

Implement centralized exception handling.

Return consistent error responses.

Handle:

Validation failures.
Missing resources.
Unauthorized access.
Forbidden access.
Booking conflicts.
Database errors.
Concurrency conflicts.

Do not expose internal exception details to API consumers.

10. Testing

Implement comprehensive automated tests.

Unit tests

Test:

Booking creation rules.
Booking status transitions.
Availability calculations.
Booking policy validation.
Request validation.
Business rules.
Integration tests

Test:

Authentication.
Booking creation.
Booking cancellation.
Booking confirmation.
Availability retrieval.
Database constraints.
Authorization.
Concurrent booking requests.

Include a concurrency test where multiple requests attempt to reserve the same appointment slot.

Only one request should succeed when the slot has capacity one.

Use Testcontainers with PostgreSQL for integration tests.

11. Logging and observability

Implement structured logging.

Log:

Booking creation.
Booking cancellation.
Booking confirmation.
Authentication events.
Booking conflicts.
Unexpected application errors.

Avoid logging sensitive patient information.

Use correlation IDs to trace requests across the application.

12. Development guidelines

Follow:

Vertical Slice Architecture.
SOLID principles.
Clean Code principles.
Domain-driven design principles where appropriate.
Separation of concerns.
Asynchronous programming.
Dependency injection.
Strong typing.
Consistent naming conventions.

Avoid:

Anemic architecture with unnecessary service layers.
Generic repositories that hide EF Core capabilities.
Massive controllers.
Business logic inside controllers.
Duplicated business rules.
Over-engineering.
Unnecessary abstractions.

Each feature should be independently understandable and maintainable.

13. Implementation approach

Build the project incrementally. Assume a single clinic and no online payments. The first release covers authentication, availability and booking; extended administration and reporting follow.

Start by providing:

Solution architecture.
Project structure.
Database schema.
Entity relationship diagram.
Core domain entities.
EF Core configurations.
Authentication and authorization.
Booking management.
Availability management.
Customer management.
Doctor and service management.
Administration.
Reporting.
Automated tests.

For every feature:

Explain the business use case.
Show the folder structure.
Create the necessary files.
Provide complete working code.
Explain important architectural decisions.
Include validation.
Include authorization.
Include tests.

Do not skip implementation details.

Do not generate pseudocode when working code is expected.

Final objective

Build ApointMed as a secure, reliable, production-ready ASP.NET Core doctor appointment booking API using Vertical Slice Architecture, Entity Framework Core, and PostgreSQL.

The backend must be the single source of truth for booking availability and must guarantee concurrency-safe booking operations.