# Data-rights runbook

This runbook covers access and deletion requests under POPIA. Qualified legal
counsel must approve anything marked **legal check** before it is used with a
real patient.

## Self-service export

Signed-in users can call:

```http
GET /api/privacy/export
Authorization: Bearer <access token>
```

The response contains the account identity fields, roles, consent record,
customer profile, appointment summaries and the user's privacy requests. It
does not include password hashes, refresh tokens or other users' data. The
request is recorded in `AuditLogs` as `personal_data_exported`.

The app's privacy screen currently submits a **data access request** rather
than downloading the JSON file. A staff member can use this endpoint or the
approved export process to respond. Deliver the data through a verified
channel and do not paste it into a support ticket.

## Request intake and tracking

1. The patient signs in and submits a request from the app or calls
   `POST /api/privacy/requests` with `{"type":"Access"}` or
   `{"type":"Deletion"}`.
2. The patient can list their own requests with `GET /api/privacy/requests`.
3. An administrator with `privacy.manage` can use the app's **Privacy
   requests** screen (Overview → Privacy requests) or the API. The API lists
   requests with `GET /api/admin/privacy-requests` and resolves one with
   `PUT /api/admin/privacy-requests/{id}` using `status` `Completed` or
   `Rejected` and an optional `resolution`.
4. The submit and resolve actions are audited. Only one open request of each
   type may exist per user.

## Identity verification

Before disclosing data or acting on a deletion request, verify that the
requester is the account holder or an authorised person. Use the clinic's
approved identity-verification method. Record the verification outcome in the
request resolution without copying identity documents into the case record.

## Access requests

1. Confirm the scope and identity.
2. Produce the user's own data using the export endpoint or the approved
   clinic process.
3. Send it securely (clinic-approved encrypted channel).
4. Mark the request `Completed` with a resolution that records the delivery
   date and channel, not the personal data itself.

## Deletion requests

1. Confirm identity and check whether the request is for the whole account or
   specific data.
2. Identify active or future appointments and explain any cancellation or
   retention consequence.
3. **Legal check:** decide what must be retained (for example healthcare
   records, tax records, security audit entries, legal holds) and what may be
   deleted or de-identified.
4. Perform the approved deletion/de-identification in a controlled change or
   approved database procedure. The current API does not automate account
   erasure; marking a request `Completed` does not delete any data.
5. Account for backups and monitoring data under the approved retention
   schedule.
6. Mark the request `Completed` or `Rejected` with a reason. Do not mark it
   completed until the approved action has been performed.

**Legal check:** confirm the response deadline and any allowed extension
before communicating with the requester. The clinic should track requests so
that they are answered within the period required by POPIA and the clinic's
approved policy.

## Evidence and support

Keep the request record, resolution, audit entries and delivery evidence for
the approved accountability period. Escalate suspected security incidents to
the breach procedure in `breach-procedure.md`.
