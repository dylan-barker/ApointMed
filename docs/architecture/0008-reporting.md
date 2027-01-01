# Reporting

- `GET /api/admin/reports?from=YYYY-MM-DD&to=YYYY-MM-DD` returns aggregate bookings by status, doctor and service for clinic-local dates, with no patient details.
- Cancellation rate is `Cancelled / total bookings`; no-show rate is `NoShow / total bookings`.
- Utilisation is non-cancelled booked minutes divided by scheduled doctor capacity minutes over the range, accounting for working hours, schedule exceptions, holidays and blocked periods.
- Report date ranges are limited to 366 days.
