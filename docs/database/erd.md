# Entity relationship diagram

This diagram reflects the initial database migration (`InitialCreate`). Table and column names are
PascalCase and quoted in raw SQL because they use the EF Core defaults; timestamps are stored as
`timestamptz`. PostgreSQL's `xmin` system column is mapped as an optimistic concurrency token on every
application entity (except the `BookingResource` reservation rows and owned types).

```mermaid
erDiagram
  USER ||--o| CUSTOMER : "is"
  USER ||--o| DOCTOR : "is"
  USER ||--o{ REFRESH_TOKEN : "owns"
  USER ||--o{ IDEMPOTENCY_RECORD : "submits"
  USER ||--o{ AUDIT_LOG : "performs"

  ROLE ||--o{ ROLE_PERMISSION : "grants"
  PERMISSION ||--o{ ROLE_PERMISSION : "granted by"
  USER }o--o{ ROLE : "AspNetUserRoles"

  CUSTOMER ||--o{ BOOKING : "makes"
  DOCTOR ||--o{ BOOKING : "attends"
  SERVICE ||--o{ BOOKING : "defines"

  DOCTOR }o--o{ SERVICE : "DoctorServices"
  DOCTOR }o--o{ SPECIALTY : "DoctorSpecialties"
  DOCTOR ||--o{ WORKING_HOURS : "works"
  DOCTOR ||--o{ SCHEDULE_EXCEPTION : "overrides"
  DOCTOR ||--o{ BLOCKED_PERIOD : "blocks"

  SERVICE }o--o{ RESOURCE_TYPE : "ServiceResourceTypes"
  RESOURCE_TYPE ||--o{ RESOURCE : "groups"

  BOOKING ||--o{ BOOKING_RESOURCE : "reserves"
  RESOURCE ||--o{ BOOKING_RESOURCE : "allocated in"

  USER {
    uuid Id PK
    string Email
    string FirstName
    string LastName
    bool IsActive
    timestamptz LastLoginAtUtc
    timestamptz PrivacyConsentAtUtc
    string PrivacyConsentVersion
  }
  ROLE {
    uuid Id PK "seeded fixed GUID"
    string Name UK "Patient, Doctor, Administrator"
  }
  PERMISSION {
    uuid Id PK "seeded fixed GUID"
    string Name UK
    string Description
  }
  ROLE_PERMISSION {
    uuid RoleId PK,FK
    uuid PermissionId PK,FK
  }
  CUSTOMER {
    uuid Id PK
    uuid UserId FK,UK
    bool IsActive
  }
  DOCTOR {
    uuid Id PK
    uuid UserId FK,UK
    string PracticeNumber UK
    string Bio
    int Capacity ">= 1, default 1"
    bool IsActive
  }
  SPECIALTY {
    uuid Id PK
    string Name UK
    string Description
    bool IsActive
  }
  SERVICE {
    uuid Id PK
    string Name UK
    string Description
    int DurationMinutes "> 0"
    numeric Price ">= 0"
    bool IsActive
  }
  RESOURCE_TYPE {
    uuid Id PK
    string Name UK
    string Description
    bool IsActive
  }
  RESOURCE {
    uuid Id PK
    uuid ResourceTypeId FK,UK
    string Name UK
    int Capacity ">= 1, default 1"
    bool IsActive
  }
  BOOKING {
    uuid Id PK
    uuid CustomerId FK
    uuid DoctorId FK
    uuid ServiceId FK
    timestamptz StartDateTimeUtc
    timestamptz EndDateTimeUtc
    string Status "Pending, Confirmed, Cancelled, Completed, NoShow"
    string Notes
    numeric PriceAtBooking ">= 0"
    int DoctorCapacityUnit ">= 1, default 1"
    timestamptz PendingExpiresAtUtc
    string CancellationReason "required iff Cancelled"
    timestamptz CancelledAtUtc "required iff Cancelled"
  }
  BOOKING_RESOURCE {
    uuid BookingId PK,FK
    uuid ResourceId PK,FK
    int CapacityUnit PK ">= 1"
    timestamptz StartDateTimeUtc
    timestamptz EndDateTimeUtc
  }
  WORKING_HOURS {
    uuid Id PK
    uuid DoctorId FK
    string DayOfWeek "enum name"
    time StartTime
    time EndTime
    bool IsActive
  }
  SCHEDULE_EXCEPTION {
    uuid Id PK
    uuid DoctorId FK
    date Date
    bool IsAvailable
    time StartTime
    time EndTime
    string Reason
  }
  BLOCKED_PERIOD {
    uuid Id PK
    uuid DoctorId FK
    timestamptz StartDateTimeUtc
    timestamptz EndDateTimeUtc
    string Reason
    bool IsActive
  }
  HOLIDAY {
    uuid Id PK
    date Date UK
    string Name
    bool IsActive
  }
  BOOKING_POLICY {
    int Id PK "singleton, Id = 1"
    string ClinicTimeZoneId "IANA name"
    int PendingHoldHours
    int PendingExpiryBeforeAppointmentMinutes
    int PatientCancellationCutoffHours
    int MinimumBookingNoticeMinutes
    int BookingWindowDays
    int SlotIntervalMinutes
  }
  REFRESH_TOKEN {
    uuid Id PK
    uuid UserId FK
    string TokenHash UK
    uuid FamilyId
    timestamptz ExpiresAtUtc "after CreatedAtUtc"
    timestamptz RevokedAtUtc
    string ReplacedByTokenHash
  }
  IDEMPOTENCY_RECORD {
    uuid Id PK
    uuid UserId FK
    string Endpoint
    string IdempotencyKey
    string RequestHash
    int ResponseStatusCode "100-599"
    string ResponseBody
    timestamptz ExpiresAtUtc
  }
  AUDIT_LOG {
    uuid Id PK
    uuid UserId FK
    string Action
    string EntityName
    string EntityId
    string OldValues
    string NewValues
    string CorrelationId
    string IpAddress
  }
```

Join tables `DoctorService`, `DoctorSpecialty`, `ServiceResourceType` and `RolePermission` use composite
primary keys. `BookingResource` uses `(BookingId, ResourceId, CapacityUnit)` as its primary key.
ASP.NET Core Identity adds `AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`,
`AspNetUserLogins`, `AspNetUserTokens`, `AspNetRoleClaims` and `AspNetUserPasskeys`; the domain
`ROLE` and `PERMISSION` tables above are `AspNetRoles`, `Permissions` and `RolePermissions`.

## Concurrency and integrity rules

| Rule | Enforcement |
| --- | --- |
| No overlapping active bookings for the same doctor capacity unit | `ex_bookings_doctor_capacity_active` (`EXCLUDE USING gist` on `DoctorId`, `DoctorCapacityUnit`, `tstzrange(StartDateTimeUtc, EndDateTimeUtc, '[)')` where status is `Pending` or `Confirmed`) |
| A patient cannot be in two active bookings at once | `ex_bookings_customer_active` (`EXCLUDE USING gist` on `CustomerId`, time range, same active status filter) |
| A resource capacity unit cannot be double-booked | `ex_booking_resources_resource_capacity` (`EXCLUDE USING gist` on `ResourceId`, `CapacityUnit`, time range) |
| Back-to-back appointments are allowed | `tstzrange` uses a half-open `'[)'` bound |
| Cancelling a booking releases resources | Application deletes its `BookingResources`; deleting a booking cascades reservations |
| History is never hard-deleted | `Bookings` reference `Customers`, `Doctors` and `Services` with `ON DELETE RESTRICT`; profiles use `IsActive` |
| Booking state is consistent | Check constraints validate status names, cancellation reason/timestamp consistency, pending expiry and positive ranges |

The exclusion constraints and `CREATE EXTENSION IF NOT EXISTS btree_gist` are written as raw SQL in the
migration. EF Core does not model exclusion constraints, so they are not present in
`AppDbContextModelSnapshot.cs`; keep them when writing future migrations.

## Booking lifecycle

```text
Pending   -> Confirmed | Cancelled
Confirmed -> Pending (reschedule) | Cancelled | Completed | NoShow
```

`Cancelled`, `Completed` and `NoShow` are terminal. Rules live in `Booking.CanTransition` and
`Booking.TransitionTo`.

## Seeding

- The migration seeds roles, the 20 permissions, role-permission mappings and the singleton
  `BookingPolicy` (clinic time zone `Africa/Johannesburg`, 15-minute slots, 60-day window).
- On startup, `Database:MigrateOnStartup` applies migrations.
- In Development, `Database:SeedDevelopmentData` seeds reference data and (when
  `DevelopmentSeed:DoctorPassword` is set) two sample doctors.
- `InitialAdmin:Email` and `InitialAdmin:Password` create the first administrator idempotently.
