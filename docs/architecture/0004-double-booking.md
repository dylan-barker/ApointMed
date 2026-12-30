# Double-booking prevention

- Use row locks (`SELECT ... FOR UPDATE` on doctor, then resource rows in ascending ID order) plus PostgreSQL exclusion constraints on active bookings.
- The database constraint is the final guarantee; server-side availability checks alone are not enough.
- No online payments are in scope.
