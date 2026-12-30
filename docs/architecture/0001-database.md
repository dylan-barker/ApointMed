# Database: PostgreSQL 18 with EF Core 10

- Use PostgreSQL 18 with EF Core 10 and `Npgsql.EntityFrameworkCore.PostgreSQL` 10.x.
- PostgreSQL 19 is still very new, so move to it later.
- Use EF Core migrations for all schema changes, including extensions and exclusion constraints.
- Store instants as `timestamptz` in UTC and time zones as IANA identifiers.
