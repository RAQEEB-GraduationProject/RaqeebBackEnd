# RAQEEB – Audit log (for the dashboard team)

Admin-only page: **who did what, to what, when, from where, and whether it worked** – for the Admin's own hospital.

## What is recorded (automatically, by the backend)
- **Every change**: create / update / deactivate / delete of users, patients, assignments, medical history, labs, imaging,
  chemotherapy, treatments, journal, appointments, check-ins, alert acknowledgements, password changes.
- **Every login attempt** – successful and failed (wrong password, wrong role, locked account).
- **Sensitive reads**: opening a diagnostic PDF, exporting the audit log.
- Rejected requests (e.g. validation errors) are recorded as **Failed** with the reason.
- Not recorded: normal page loads (lists, details) and requests refused before reaching the API (401/403).
- **Never recorded**: passwords or request bodies. Entries cannot be edited or deleted.

## 1. The list – `GET /api/AuditLogs`
All filters optional (query string):

| Param | Example | Meaning |
|---|---|---|
| `from`, `to` | `2026-12-01`, `2026-12-05` | UTC dates; `to` without a time = whole day |
| `userName` | `demo` | part of username or full name |
| `userId` | `…` | one exact user |
| `action` | `PatientUpdated` | exact code (dropdown from `/actions`) |
| `entityType`, `entityId` | `Patient`, `3f6c…` | one record |
| `patientId` | `3f6c…` | everything about one patient |
| `outcome` | `success` / `failed` | |
| `search` | `ROLE_NOT` | text in description, user, path or details |
| `page`, `pageSize` | `1`, `50` | pageSize 1–200 (default 50) |

Response `data`:
```json
{ "items": [ {
    "id": 1532, "createdAt": "2026-12-05T10:14:03Z",
    "userId": "…", "userName": "admin", "fullName": "Hospital Admin", "role": "Admin",
    "action": "PatientUpdated", "description": "Updated a patient profile",
    "entityType": "Patient", "entityId": "3f6c…", "patientId": "3f6c…", "patientName": "Demo Patient",
    "succeeded": true, "statusCode": 200, "details": null,
    "httpMethod": "PUT", "path": "/api/Patients/3f6c…", "ipAddress": "41.33.x.x", "userAgent": "Mozilla/5.0 …" } ],
  "totalCount": 240, "page": 1, "pageSize": 50, "totalPages": 5 }
```
Newest first. Failed rows: `succeeded: false` + `details` like `"INVALID_CREDENTIALS: Invalid username or password."`.

## 2. Filter dropdown – `GET /api/AuditLogs/actions`
`data` = list of action codes (e.g. `Login`, `PatientCreated`, `CheckInSubmitted`, …).

## 3. Export – `GET /api/AuditLogs/export?…same filters…`
Returns a **CSV file** (max 10,000 newest rows, opens in Excel with Arabic names). Download it with the token
(axios `responseType: "blob"`, then save). The export itself is recorded in the log.

## Suggested page
Table: Time (local) · User (+ role) · Action/Description · Patient · Result (green Success / red Failed) · IP.
Filters bar: date range, user, action dropdown, outcome, search. Row click → side panel with all fields
(details, path, user agent). "Export CSV" button. On a patient page: link "View history" → `?patientId=…`.
Errors: 400 `VALIDATION_ERROR` (bad filter), 401 → login, 403 → not Admin.
