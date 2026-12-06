# RAQEEB – Mobile Home screen API (for the Flutter team)

One call returns everything the Home screen needs.

```
GET https://raqeeb.tryasp.net/api/Patients/{patientId}/home
Authorization: Bearer <token>
Accept-Language: ar        (optional, only changes the doctor's title: "Dr." / "د.")
```

- **Patient accounts only** (`patientId` = the `patientId` from the login response). Doctor / Nurse / Caregiver = 403. Another patient's id = 404.
- Every block can be `null` / empty. **Hide a block when its data is null.**
- Times are **UTC** (ISO 8601): show them in the phone's time zone.
- Texts that never change (button labels, risk banner sentences) live in the app, in both languages. The server sends codes.

## Response (200)

```json
{
  "success": true,
  "message": "Home retrieved successfully.",
  "data": {
    "patientId": "…",
    "patient": { "fullName": "Fatima Al-Otaibi", "photoUrl": null },
    "treatment": {
      "chemotherapyId": "…", "protocolId": "…", "protocolName": "AC-T", "regimen": "Doxorubicin + Cyclophosphamide, then Paclitaxel",
      "currentCycle": 3, "totalCycles": 8, "cycleStartDate": "2026-11-28",
      "dayInCycle": 5, "cycleLengthDays": 21,
      "nadirStartDay": 7, "nadirEndDay": 10, "isInNadirWindow": false, "monitoringPhase": "Standard",
      "nextInfusionDate": "2026-12-19", "isNextInfusionOverdue": false,
      "treatmentStatus": "Active", "updatedAt": "2026-12-01T09:00:00Z"
    },
    "currentRisk": { "color": "Yellow", "riskLevel": "Moderate", "updatedAt": "2026-12-02T07:10:00Z", "checkInId": "…" },
    "checkIns": {
      "slots": [
        { "type": "Morning", "dueAt": "2026-12-02T06:00:00Z", "status": "Submitted", "submittedAt": "2026-12-02T07:10:00Z" },
        { "type": "Evening", "dueAt": "2026-12-02T18:30:00Z", "status": "Pending", "submittedAt": null }
      ],
      "next": { "type": "Evening", "dueAt": "2026-12-02T18:30:00Z", "status": "Pending", "submittedAt": null }
    },
    "vitals": {
      "heartRate": { "value": 62, "unit": "bpm", "measuredAt": "2026-12-02T07:10:00Z" },
      "spo2": { "value": 98, "unit": "%", "measuredAt": "2026-12-02T07:10:00Z" }
    },
    "nextMedication": null,
    "careTeam": [
      { "userId": "…", "name": "Khalid Al-Mansoor", "shortName": "Dr. Khalid A.", "role": "Doctor", "phoneNumber": "0100…", "photoUrl": null },
      { "userId": "…", "name": "Sarah Nabil", "shortName": "Sarah N.", "role": "Nurse", "phoneNumber": null, "photoUrl": null }
    ],
    "unreadNotifications": 0,
    "generatedAt": "2026-12-02T10:00:00Z"
  }
}
```

## Block rules

| Block | Rule |
|---|---|
| `patient` | Name only. `photoUrl` is `null` for now: show the **initials**. |
| `treatment` | `null` = no Active chemotherapy record: hide the "Cycle 3 • Day 5" line. `dayInCycle` is calculated by the server (Cairo date). If it is bigger than `cycleLengthDays` the next infusion is late (`isNextInfusionOverdue`). |
| `currentRisk` | Only when the **latest** check-in of the last 24 h is **Moderate or higher**. `Yellow` = Moderate, `Orange` = High, `Red` = Urgent. Green = no banner (`null`). Acknowledging the alert on the dashboard does not change it. |
| `checkIns.slots` | Today's slots (Cairo day): Morning 08:00 and Evening 20:30 (same for every patient). `status`: `Pending` (can start at any time), `Submitted`, `Missed` (4 h after the due time). `next` = first Pending slot, or `null`. |
| `vitals` | Only the **numbers** (no range, no chart). Latest typed values of the last 24 h; `null` when nothing recent. |
| `nextMedication` | Always `null` for now (medications module comes later). |
| `careTeam` | The patient's assigned doctor and nurse. `phoneNumber` is the person's own number (may be `null`). |
| `unreadNotifications` | Always `0` for now. |

## Not in this response (removed / postponed)

- **Mood card** ("How are you feeling right now?"): removed from the design.
- **SOS button**: postponed, no backend yet.
- **Clinic Directory**: postponed.

## Risk banner sentences (one fixed sentence per colour) – PROPOSAL, needs the doctors' approval

| Colour | English | Arabic |
|---|---|---|
| Yellow | Your check-in needs attention | تقييمك يحتاج إلى متابعة |
| Orange | Your symptoms need prompt attention from your care team | أعراضك تحتاج إلى متابعة سريعة من فريقك الطبي |
| Red | Urgent: please contact your care team now | عاجل: تواصل مع فريقك الطبي الآن |

## Check-in changes needed by Home (`POST /api/Patients/{patientId}/checkins`)

```json
{
  "type": "Evening",
  "feelsFine": false,
  "vitals": { "heartRate": 62, "spo2": 98, "temperature": 36.8 },
  "symptoms": [ { "code": "nausea", "answers": [ { "questionId": "SYM-01-Q1", "value": "mild" } ] } ]
}
```

- `type`: `Morning` or `Evening`. Optional (if missing, the server decides from the time) – **please send it**.
- `feelsFine: true` = "I feel fine": `symptoms` must be `[]`. Otherwise at least one symptom is required (400 `INVALID_CHECKIN_ANSWERS`).
- `vitals` (Step 1, typed by the patient): all fields optional. Allowed: heartRate 20–250, spo2 50–100, temperature 30–45. They feed the Home vitals cards.
- The check-in response now also has `type` and `feelsFine`.
- A patient may still send more than one check-in per day.
