import http from 'k6/http';
import { sleep } from 'k6';
import {
  BASE_URL,
  discoverAvailableDates,
  discoverCatalog,
  registerPatient,
} from './common.js';

export const options = {
  scenarios: {
    slot_search: {
      executor: 'ramping-vus',
      startVUs: 1,
      stages: [
        { duration: __ENV.RAMP_UP || '30s', target: Number(__ENV.VUS || 10) },
        { duration: __ENV.HOLD || '2m', target: Number(__ENV.VUS || 10) },
        { duration: __ENV.RAMP_DOWN || '30s', target: 0 },
      ],
    },
  },
  thresholds: {
    http_req_failed: ['rate<0.05'],
    http_req_duration: ['p(95)<1000'],
  },
};

export function setup() {
  const patient = registerPatient();
  const catalog = discoverCatalog(patient.token);
  const dates = discoverAvailableDates(patient.token, catalog.doctorId, catalog.serviceId);
  return { token: patient.token, ...catalog, dates };
}

export default function (data) {
  const date = data.dates[Math.floor(Math.random() * data.dates.length)];
  const response = http.get(
    `${BASE_URL}/api/availability/slots` +
      `?doctorId=${data.doctorId}&serviceId=${data.serviceId}&date=${date}`,
    { headers: { Authorization: `Bearer ${data.token}` } }
  );
  if (response.status !== 200) {
    console.warn(`Slot search returned ${response.status}`);
  }
  sleep(0.2);
}
