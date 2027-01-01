# Load-test report

**Date:** 2027-01-01. **Harness:** `grafana/k6` in Docker. **Target:** local
Debug build of the API on Windows, PostgreSQL 18 in Docker, seeded development
clinic. Load-test rate limits were raised; TLS/reverse proxy and monitoring
were not in the path. This is a smoke-level engineering run, not a
production capacity certificate.

## Slot search

- Script: `tests/load/slot-search.js`
- 5 VUs, 10s ramp, 20s hold, 10s ramp-down (40s total)
- 680 HTTP requests, 16.13 requests/second
- 677 iterations, 0 failed requests
- HTTP p95: 32.63 ms; median: 18.53 ms
- All thresholds passed: `http_req_failed` 0%, p95 < 1000 ms

## Booking and cancellation

- Script: `tests/load/booking.js`
- 3 VUs, 4 temporary patients, 10s ramp, 20s hold, 10s ramp-down (40s total)
- 273 HTTP requests, 6.69 requests/second
- 89 booking iterations; 89 created (100%), 0 conflicts, 0 server errors,
  0 cancellation failures
- HTTP p95: 54.66 ms; median: 18.46 ms
- All thresholds passed: no 5xx, no cancellation failure, booking success
  rate > 50%, p95 < 1500 ms

## Index/queries conclusion

No query or index change was justified by this dev-size run. The existing
availability, booking and retention indexes remain unchanged. Re-run both
scripts against production-like data, multiple API instances and a shared
rate-limiter decision before accepting launch capacity. Record the production
measurement in `docs/acceptance-testing.md`.
