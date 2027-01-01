import http from 'k6/http';
import { check, sleep } from 'k6';
import { Counter, Rate } from 'k6/metrics';
import {
  availableSlots,
  BASE_URL,
  discoverAvailableDates,
  discoverCatalog,
  jsonHeaders,
  registerPatient,
} from './common.js';

const bookingCreated = new Rate('booking_created');
const bookingConflicts = new Counter('booking_conflicts');
const bookingServerErrors = new Counter('booking_server_errors');
const cancellationFailures = new Counter('booking_cancellation_failures');

export const options = {
  scenarios: {
    booking: {
      executor: 'ramping-vus',
      startVUs: 1,
      stages: [
        { duration: __ENV.RAMP_UP || '30s', target: Number(__ENV.VUS || 5) },
        { duration: __ENV.HOLD || '2m', target: Number(__ENV.VUS || 5) },
        { duration: __ENV.RAMP_DOWN || '30s', target: 0 },
      ],
    },
  },
  thresholds: {
    booking_server_errors: ['count==0'],
    booking_cancellation_failures: ['count==0'],
    booking_created: ['rate>0.5'],
    http_req_duration: ['p(95)<1500'],
  },
};

export function setup() {
  const patientCount = Math.max(1, Number(__ENV.PATIENT_COUNT || 10));
  const patients = [];
  for (let index = 0; index < patientCount; index += 1) {
    patients.push(registerPatient());
  }
  const catalog = discoverCatalog(patients[0].token);
  const dates = discoverAvailableDates(
    patients[0].token,
    catalog.doctorId,
    catalog.serviceId
  );
  return { patients, ...catalog, dates };
}

export default function (data) {
  const patient = data.patients[(__VU - 1) % data.patients.length];
  const date = data.dates[Math.floor(Math.random() * data.dates.length)];
  const slots = availableSlots(patient.token, data.doctorId, data.serviceId, date);
  if (slots.length === 0) {
    sleep(1);
    return;
  }

  const slot = slots[Math.floor(Math.random() * slots.length)];
  const idempotencyKey = `load-${__VU}-${__ITER}-${Date.now()}-${Math.random()}`;
  const response = http.post(
    `${BASE_URL}/api/bookings`,
    JSON.stringify({
      doctorId: data.doctorId,
      serviceId: data.serviceId,
      startDateTimeUtc: slot.startDateTimeUtc,
    }),
    {
      ...jsonHeaders(patient.token),
      headers: {
        ...jsonHeaders(patient.token).headers,
        'Idempotency-Key': idempotencyKey,
      },
    }
  );

  if (response.status === 201) {
    bookingCreated.add(true);
    const bookingId = response.json().id;
    const cancel = http.post(
      `${BASE_URL}/api/bookings/${bookingId}/cancel`,
      JSON.stringify({ reason: 'PatientRequest' }),
      jsonHeaders(patient.token)
    );
    if (cancel.status !== 200) {
      cancellationFailures.add(1);
    }
  } else if (response.status === 409) {
    bookingCreated.add(false);
    bookingConflicts.add(1);
  } else {
    bookingCreated.add(false);
    if (response.status >= 500) {
      bookingServerErrors.add(1);
    }
  }

  check(response, { 'booking response is expected': (result) => [201, 409].includes(result.status) });
  sleep(1);
}
