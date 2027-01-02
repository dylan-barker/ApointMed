# Load tests

The k6 scripts exercise authenticated slot search and booking. They expect a
running API with at least one active doctor, an active service and bookable
working hours. The development seeder provides this data.

Start PostgreSQL and the API with development seed data, for example:

```bash
docker compose up -d postgres
export ConnectionStrings__Default="Host=localhost;Port=5432;Database=appointmed;Username=appointmed;Password=<POSTGRES_PASSWORD>"
export Database__MigrateOnStartup=true
export Database__SeedDevelopmentData=true
export DevelopmentSeed__DoctorPassword='<DEVELOPMENT_DOCTOR_PASSWORD>'
export RateLimiting__PermitLimit=100000
export AuthRateLimiting__PermitLimit=100000
dotnet run --project backend/AppointMed.Api
```

The scripts register a small number of temporary patient accounts and discover
a doctor, an active service and available dates through the API. They do not
require an administrator account. Set `DOCTOR_ID` and `SERVICE_ID` to skip
discovery when using a prepared environment.

Run the scripts with Docker:

```bash
docker run --rm -i --add-host=host.docker.internal:host-gateway \
  -v "$PWD/tests/load:/scripts" -w /scripts \
  -e BASE_URL=http://host.docker.internal:5080 \
  -e VUS=10 \
  grafana/k6 run slot-search.js

docker run --rm -i --add-host=host.docker.internal:host-gateway \
  -v "$PWD/tests/load:/scripts" -w /scripts \
  -e BASE_URL=http://host.docker.internal:5080 \
  -e VUS=5 -e PATIENT_COUNT=10 \
  grafana/k6 run booking.js
```

Record the k6 summary, error rate, p95 latency and conflict count in the
launch report. Raise rate limits only in the load-test environment. A
production-like database and production-sized data set should be used for the
launch measurement; the development seeder is a smoke-test fixture.
