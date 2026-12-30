# Booking flow

- A patient submits a booking request with status Pending.
- A doctor or administrator confirms it.
- Pending and Confirmed bookings both block the slot.
- Unconfirmed Pending bookings expire to Cancelled with reason Expired.
