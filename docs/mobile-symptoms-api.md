# RAQEEB – Daily check-in symptoms (for the Flutter team)

The **Symptoms screen** gets its symptoms and follow-up questions from the backend.
**Do not hard-code the questions** – the medical team will change wording, options and grading,
and the app must pick that up without a new release.

## 1. Get the questions

```
GET https://raqeeb.tryasp.net/api/Symptoms
Authorization: Bearer <token from login>
```

- Any signed-in user can call it (patient or caregiver).
- No token / expired token → **401** → send the user back to login.
- The questions are the same for every patient, so you can **cache** them and refresh when `version` changes
  (or simply load them each time the Symptoms screen opens).

## 2. Response – 200

```json
{
  "success": true,
  "message": "Symptom library retrieved successfully.",
  "errorCode": null,
  "errors": [],
  "data": {
    "version": "1.0",
    "symptoms": [
      {
        "id": "SYM-01",
        "code": "nausea",
        "nameEn": "Nausea",
        "nameAr": "غثيان",
        "category": "Digestive",
        "categoryAr": "الجهاز الهضمي",
        "questions": [
          {
            "id": "SYM-01-Q3",
            "order": 3,
            "textEn": "Does it affect your ability to eat?",
            "textAr": "هل يؤثر على قدرتك على الأكل؟",
            "type": "single_choice",
            "options": [
              { "value": "eat_normally", "labelEn": "No, I eat normally", "labelAr": "لا، آكل بشكل طبيعي" },
              { "value": "eat_less",     "labelEn": "I eat less than usual", "labelAr": "آكل أقل من المعتاد" }
            ]
          }
        ]
      },
      {
        "id": "SYM-03",
        "code": "diarrhea",
        "nameEn": "Diarrhea",
        "nameAr": "إسهال",
        "category": "Digestive",
        "categoryAr": "الجهاز الهضمي",
        "questions": [
          {
            "id": "SYM-03-Q1",
            "order": 1,
            "textEn": "How many bowel movements have you had today?",
            "textAr": "كم مرة تبرزتِ اليوم؟",
            "type": "number",
            "min": 0,
            "max": 30,
            "unitEn": "times",
            "unitAr": "مرات"
          }
        ]
      }
    ],
    "warningSigns": [
      { "en": "Shortness of breath", "ar": "ضيق في التنفس" }
    ]
  }
}
```

(Shortened – the real response has 5 symptoms × 5 questions and 9 warning signs.)

## 3. How to draw it (your own UI)

| Field | Use |
|---|---|
| `nameEn` / `nameAr` | Symptom name – pick by the app language (AR/EN setting). |
| `category` / `categoryAr` | Optional grouping on the Symptoms screen (Digestive, General, Pain & Neuro). |
| `questions` | Already sorted by `order`. Show them in this order. |
| `textEn` / `textAr` | The question text. |
| `type: "single_choice"` | Show `options` as buttons / radio list. The patient picks **exactly one**. |
| `type: "number"` | Number field (whole numbers) between `min` and `max`, with `unitEn` / `unitAr` next to it. |
| `labelEn` / `labelAr` | Option text shown to the patient. |
| `value` | What you send back later – never show it. |
| `warningSigns` | Emergency list for the SOS / "contact your care team" screen. Not part of the questions. |

Flow: the patient selects **one or more symptoms** → show the 5 questions of **each** selected symptom → collect the answers.

Notes:
- `options` only exists on `single_choice` questions; `min`, `max`, `unitEn`, `unitAr` only on `number` questions.
  In Dart read them as nullable (`json['options'] as List?`).
- Keep `code` (symptom), `id` (question) and `value` (option) exactly as received – these are what the backend checks.
- The response has **no grades and no "urgent" flags on purpose**. The backend grades the answers itself
  (CTCAE rule engine) so the result is trustworthy and the doctors can adjust the rules without an app update.

## 4. Send the answers

```
POST https://raqeeb.tryasp.net/api/Patients/{patientId}/checkins
Authorization: Bearer <token>
```

- `patientId` = the `patientId` from the login response.
- Allowed for **Patient** (own profile) and **Caregiver** (assigned patient).
- Send **every question** of each selected symptom. Send ids and values only – **never grades**.
- Number answers can be sent as `5` or `"5"`.

```json
{
  "symptoms": [
    {
      "code": "nausea",
      "answers": [
        { "questionId": "SYM-01-Q1", "value": "moderate" },
        { "questionId": "SYM-01-Q2", "value": "1_2_days" },
        { "questionId": "SYM-01-Q3", "value": "eat_less" },
        { "questionId": "SYM-01-Q4", "value": "normal" },
        { "questionId": "SYM-01-Q5", "value": "some" }
      ]
    },
    {
      "code": "diarrhea",
      "answers": [
        { "questionId": "SYM-03-Q1", "value": 5 },
        { "questionId": "SYM-03-Q2", "value": "1_3" },
        { "questionId": "SYM-03-Q3", "value": "no" },
        { "questionId": "SYM-03-Q4", "value": "no" },
        { "questionId": "SYM-03-Q5", "value": "yes" }
      ]
    }
  ]
}
```

### Success – 201

```json
{
  "success": true,
  "message": "Check-in sent successfully.",
  "data": {
    "checkInId": "…",
    "patientId": "…",
    "checkInDate": "2026-11-30T00:00:00",
    "submittedAt": "2026-11-30T19:05:12Z",
    "submittedBy": { "userId": "…", "name": "Demo Patient" },
    "overallGrade": 2,
    "riskLevel": "Moderate",
    "hasUrgent": false,
    "alert": null,
    "symptoms": [
      {
        "code": "nausea", "nameEn": "Nausea", "nameAr": "غثيان",
        "grade": 2, "riskLevel": "Moderate", "isUrgent": false,
        "answers": [
          { "questionId": "SYM-01-Q1", "order": 1, "questionTextEn": "How severe is your nausea?", "questionTextAr": "…",
            "value": "moderate", "answerLabelEn": "Moderate", "answerLabelAr": "متوسط", "gradeHint": null, "isUrgent": false }
        ]
      }
    ]
  }
}
```

What to show the patient after sending:

| `riskLevel` / `alert` | Suggested screen |
|---|---|
| `alert.severity = "Urgent"` | Strong message: "Contact your care team now / use SOS". The care team is already alerted. |
| `alert.severity = "High"` | "Your care team has been informed." |
| no alert (`None` / `Low` / `Moderate`) | "Thank you, your check-in was sent." |

(The exact wording is a medical-team decision – keep it in one place in the app.)

### Errors

| HTTP | errorCode | Meaning |
|---|---|---|
| 400 | `INVALID_CHECKIN_ANSWERS` | Unknown symptom/question/option, a number out of range, a symptom sent twice, or missing answers. `errors[]` lists every problem with its `field`, e.g. `symptoms[1].answers[0].value`. |
| 400 | `VALIDATION_ERROR` | Empty body / no symptoms. |
| 401 | – | No or expired token → back to login. |
| 403 | – | The account is not a Patient or Caregiver. |
| 404 | `PATIENT_NOT_FOUND` | Wrong patientId, or not this user's patient. |
| 409 | `PATIENT_INACTIVE` | The patient profile is deactivated. |

## 5. Check-in history (for a "My check-ins" screen)

```
GET /api/Patients/{patientId}/checkins?days=30      (1-365, default 30, newest first)
GET /api/Patients/{patientId}/checkins/{checkInId}
```

Same objects as the POST result, in `data.checkIns[]`.
