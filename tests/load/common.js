import http from 'k6/http';
import { check } from 'k6';

export const BASE_URL = __ENV.BASE_URL || 'http://localhost:5080';

export function jsonHeaders(token) {
  return {
    headers: {
      Authorization: `Bearer ${token}`,
      'Content-Type': 'application/json',
    },
  };
}

export function registerPatient() {
  const suffix = `${Date.now()}-${Math.random().toString(36).slice(2, 10)}`;
  const email = `load-${suffix}@appointmed.test`;
  const response = http.post(
    `${BASE_URL}/api/auth/register`,
    JSON.stringify({
      email,
      password: 'LoadTest#Passw0rd!',
      firstName: 'Load',
      lastName: 'Patient',
      privacyConsent: true,
    }),
    { headers: { 'Content-Type': 'application/json' } }
  );
  check(response, { 'patient registered': (result) => result.status === 201 });
  if (response.status !== 201) {
    throw new Error(`Patient registration failed with status ${response.status}`);
  }
  const body = response.json();
  return { token: body.accessToken, userId: body.user.id };
}

export function discoverCatalog(token) {
  if (__ENV.DOCTOR_ID && __ENV.SERVICE_ID) {
    return { doctorId: __ENV.DOCTOR_ID, serviceId: __ENV.SERVICE_ID };
  }

  const response = http.get(`${BASE_URL}/api/doctors?isActive=true&pageSize=100`, {
    headers: { Authorization: `Bearer ${token}` },
  });
  check(response, { 'doctors listed': (result) => result.status === 200 });
  if (response.status !== 200) {
    throw new Error(`Doctor discovery failed with status ${response.status}`);
  }

  const doctors = response.json().items || [];
  for (const doctor of doctors) {
    const service = (doctor.services || []).find((candidate) => candidate.isActive);
    if (service) {
      return { doctorId: doctor.id, serviceId: service.id };
    }
  }

  throw new Error('No active doctor with an active service was found. Seed development data.');
}

export function isoDateDaysAhead(days) {
  return new Date(Date.now() + days * 86400000).toISOString().slice(0, 10);
}

export function discoverAvailableDates(token, doctorId, serviceId) {
  const from = isoDateDaysAhead(2);
  const to = isoDateDaysAhead(30);
  const url =
    `${BASE_URL}/api/availability/dates?doctorId=${doctorId}&serviceId=${serviceId}` +
    `&from=${from}&to=${to}`;
  const response = http.get(url, { headers: { Authorization: `Bearer ${token}` } });
  check(response, { 'available dates listed': (result) => result.status === 200 });
  if (response.status !== 200) {
    throw new Error(`Available dates lookup failed with status ${response.status}`);
  }

  const dates = (response.json().dates || []).map((entry) => entry.date);
  if (dates.length === 0) {
    throw new Error('No bookable dates found. Check doctor working hours and holidays.');
  }
  return dates;
}

export function availableSlots(token, doctorId, serviceId, date) {
  const url =
    `${BASE_URL}/api/availability/slots?doctorId=${doctorId}&serviceId=${serviceId}&date=${date}`;
  const response = http.get(url, { headers: { Authorization: `Bearer ${token}` } });
  check(response, { 'available slots listed': (result) => result.status === 200 });
  if (response.status !== 200) {
    return [];
  }
  return response.json().slots || [];
}
