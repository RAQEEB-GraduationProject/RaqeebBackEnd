# Caregiver assignments – API guide (dashboard + mobile)

Base URL: `https://raqeeb.tryasp.net` · every call needs `Authorization: Bearer <token>`.

## The idea

- Doctors, nurses **and caregivers** are all linked to patients with the **same endpoint**: `/api/PatientAssignments`.
- A **caregiver** (family member) can look after **several patients**; a patient can have several caregivers.
- Caregiver links have 2 extra fields: **relationship** (`Spouse, Son, Daughter, Mother, Father, Sibling, Relative, Friend, Other`, optional, any letter case) and **isPrimaryCaregiver** (exactly **one primary** per patient).
- The first caregiver of a patient becomes primary automatically. Making another one primary removes it from the old one. Unassigning the primary promotes the oldest remaining caregiver.
- The caregiver is the patient's **supervisor**: a check-in the caregiver sends is saved **on the patient**, exactly like the patient's own (same grading, same alerts), only marked "reported by <caregiver> (Daughter)".

## Dashboard – Admin

| Method | URL | What it does |
|---|---|---|
| POST | `/api/PatientAssignments` | Assign a doctor / nurse / caregiver (caregiver: + relationship, isPrimaryCaregiver) |
| GET | `/api/PatientAssignments/Assignments` | Patients with their doctors, nurses and caregivers (caregivers: relationship + primary, primary first) |
| GET | `/api/PatientAssignments/{id}` | One assignment (+ relationship, isPrimaryCaregiver) |
| **PUT** | `/api/PatientAssignments/{id}/caregiver` | **New** – change relationship / make primary (caregiver links only) |
| DELETE | `/api/PatientAssignments/{id}` | Unassign (soft) – primary moves to the next caregiver |
| PATCH | `/api/PatientAssignments/{id}/reactivate` | Reactivate (a caregiver comes back as primary only if the patient has none) |

Assign a caregiver:
```json
POST /api/PatientAssignments
{ "patientId": "GUID", "userId": "caregiver user id", "relationship": "Daughter", "isPrimaryCaregiver": false }
```
Doctors / nurses: send only `patientId` and `userId` (as before).

Edit caregiver details (full replacement, both fields required):
```json
PUT /api/PatientAssignments/{id}/caregiver
{ "relationship": "Son", "isPrimaryCaregiver": true }
```

Response `data` (create, unassign, reactivate, edit):
```json
{ "id": "GUID", "patientId": "GUID", "userId": "...", "assignedAt": "...", "isActive": true,
  "relationship": "Daughter", "isPrimaryCaregiver": true }
```

New errors:

| HTTP | errorCode | When |
|---|---|---|
| 400 | VALIDATION_ERROR | unknown relationship / PUT body missing a field |
| 400 | CAREGIVER_FIELDS_ONLY | relationship or isPrimaryCaregiver sent for a doctor / nurse |
| 404 | CAREGIVER_ASSIGNMENT_NOT_FOUND | PUT …/caregiver on a doctor / nurse link or another hospital |
| 409 | PRIMARY_CAREGIVER_REQUIRED | un-primary the only primary – make another caregiver primary instead |
| 409 | ASSIGNMENT_INACTIVE | edit a removed link – reactivate first |

(Old errors unchanged: PATIENT_NOT_FOUND, INVALID_USER, INVALID_ASSIGNMENT_ROLE, ASSIGNMENT_ALREADY_EXISTS, ASSIGNMENT_ALREADY_INACTIVE / ACTIVE.)

Also new for the dashboard:
- `GET /api/Patients/{id}/overview` → `careTeam.caregivers[]` (relationship, isPrimaryCaregiver); `careTeam.primaryCaregiver` = the primary.
- Check-ins: `submittedBy` = `{ userId, name, role, relationship, onBehalfOfPatient }`.
- Alerts: `reportedByName`, `reportedByRole`, `reportedByRelationship` → "Reported by Sara (Daughter)".
- Audit log: action `CaregiverDetailsUpdated`; caregiver actions have details "On behalf of the patient (caregiver)".

## Mobile – Caregiver app

1. Login with `loginAs: "Caregiver"`.
2. `GET /api/Caregivers/me/patients` → patient switcher:
```json
{ "totalCount": 2, "patients": [
  { "assignmentId": "...", "patientId": "...", "name": "...", "medicalRecordNumber": "...", "age": 52,
    "diagnosis": "...", "patientIsActive": true, "relationship": "Mother", "isPrimaryCaregiver": true,
    "assignedAt": "...", "lastCheckInAt": "...", "todayRiskLevel": "Moderate", "activeAlertCount": 1 } ] }
```
   `todayRiskLevel: null` = no check-in today. Patients needing attention come first.
3. Check-in for the selected patient: `POST /api/Patients/{patientId}/checkins` (same body as the patient) → `submittedBy.role = "Caregiver"`, `onBehalfOfPatient = true`.
4. If the admin unassigns the caregiver, step 3 returns **404** and the patient disappears from step 2.
