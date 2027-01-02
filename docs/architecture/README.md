# Architecture decisions

Short notes recording the decisions AppointMed is built on. Update a note in place when a decision changes, and add a new note for new decisions.

| Note | Decision |
| --- | --- |
| [0001 Database](0001-database.md) | PostgreSQL 18 with EF Core 10 and the Npgsql provider |
| [0002 Request handling](0002-request-handling.md) | Small in-house handler interfaces, no MediatR |
| [0003 Booking flow](0003-booking-flow.md) | Patient submits Pending, doctor or administrator confirms |
| [0004 Double booking](0004-double-booking.md) | Row locks plus PostgreSQL exclusion constraints |
| [0005 Platforms](0005-platforms.md) | Android, iOS and desktop web in Release 1 |
| [0006 Defaults](0006-defaults.md) | Booking policy defaults settled before Phase 2 |
| [0007 Scope](0007-scope.md) | Release 1 and Release 2 boundaries and assumptions |
| [0008 Reporting](0008-reporting.md) | Aggregate reports, rate definitions and date limits |
| [0009 Web authentication](0009-web-auth.md) | Browser refresh cookies, CSRF, memory-only access token and strict CORS |
