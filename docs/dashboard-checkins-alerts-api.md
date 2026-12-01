# RAQEEB – Daily check-ins & alerts (for the dashboard team)

Patients send daily check-ins from the mobile app. The backend grades each one (CTCAE rule engine)
and creates an **alert** for the care team when it is serious. The dashboard shows both.

## How the grade and the alert are decided (backend)

| Step | Rule |
|---|---|
| Symptom grade | Highest CTCAE grade hint among that symptom's answers (1–3). |
| Check-in grade | Highest symptom grade. Grades 4–5 are never given from patient answers. |
| Risk level | `Urgent` if any urgent warning sign, else grade 3 = `High`, 2 = `Moderate`, 1 = `Low`, none = `None`. |
| Alert | **Urgent** alert if any urgent warning sign (e.g. blood in vomit, can't keep fluids down). **High** alert if grade 3. Otherwise no alert. |

The grade hints and urgent flags come from the symptom library file and must be approved by the supervising doctor.

## 1. Alerts list (main dashboard widget)

```
GET /api/Alerts                       -> open alerts (default)
GET /api/Alerts?status=all            -> open + acknowledged
GET /api/Alerts?status=acknowledged
GET /api/Alerts?patientId={id}        -> one patient
```

- Roles: **Admin** (whole hospital), **Doctor / Nurse** (assigned patients only).
- Order: open first, then Urgent before High, then newest first. Max 200 rows.

```json
{
  "success": true,
  "data": {
    "alerts": [
      {
        "alertId": "…",
        "severity": "Urgent",
        "reason": "Urgent: Vomiting – Is there blood or dark 'coffee-ground' material in your vomit? Yes.",
        "createdAt": "2026-11-30T19:05:12Z",
        "patient": { "patientId": "…", "name": "Demo Patient", "medicalRecordNumber": "MRN-0001" },
        "checkInId": "…",
        "isAcknowledged": false,
        "acknowledgedAt": null,
        "acknowledgedByName": null
      }
    ],
    "totalCount": 1,
    "openCount": 1
  }
}
```

Tip: refresh this list every 30–60 seconds (there are no push notifications yet).

## 2. Acknowledge an alert ("I've seen it")

```
PATCH /api/Alerts/{alertId}/acknowledge
```

- Roles: **Doctor / Nurse** (assigned patients only). Admin can view but not acknowledge.
- 200 → the updated alert (`isAcknowledged: true`, `acknowledgedByName`).
- 404 `ALERT_NOT_FOUND` · 409 `ALERT_ALREADY_ACKNOWLEDGED`.

## 3. A patient's check-ins (patient details page)

```
GET /api/Patients/{patientId}/checkins?days=30      (1-365, default 30, newest first)
GET /api/Patients/{patientId}/checkins/{checkInId}  (open from an alert's checkInId)
```

- Roles: anyone who can open the patient (Admin, assigned Doctor / Nurse / Caregiver, the patient).
- Each check-in: `checkInDate`, `submittedAt`, `submittedBy`, `overallGrade`, `riskLevel`, `hasUrgent`,
  `alert` (`alertId`, `severity`, `isAcknowledged`) and `symptoms[]` (most serious first), each with
  `grade`, `riskLevel`, `isUrgent` and every `answers[]` item (question text + the answer the patient chose
  in English and Arabic, `gradeHint`, `isUrgent`).
- Suggested colours: Urgent = red, High = orange, Moderate = yellow, Low = green, None = grey.
