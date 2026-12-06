# RAQEEB – Mobile app login (for the Flutter team)

How the Flutter **Login screen** talks to the RAQEEB backend.

## 1. Server address

### Online server (use this)

```
https://raqeeb.tryasp.net
```

- Always use **https://** (not http). An http → https redirect can drop the `Authorization` header.
- Endpoints list and live testing: `https://raqeeb.tryasp.net/swagger`
- Opening the bare address shows 404. That is normal for an API; use `/api/...` or `/swagger`.
- No cleartext/network-security config is needed for the online server.

### Local server (only when testing against Mohamed's PC)


The backend runs on the developer's PC with the **`mobile`** launch profile (Visual Studio → arrow next to ▶ → `mobile`). It listens on port **5150** on all network interfaces.

| Where the app runs | Base URL |
|---|---|
| Android emulator | `http://10.0.2.2:5150` |
| iOS simulator | `http://localhost:5150` |
| Real phone (same Wi-Fi as the PC) | `http://<PC IP address>:5150` – find it with `ipconfig` (IPv4 Address), e.g. `http://192.168.1.20:5150` |

- The first time, Windows Firewall asks to allow the app: allow it on **Private networks**.
- Development uses **http** (no certificate). Android blocks plain http by default: in `android/app/src/main/AndroidManifest.xml` add `android:usesCleartextTraffic="true"` to `<application>` (development only). iOS: allow arbitrary loads in `Info.plist` for development.
- Keep the base URL in **one config constant** so it can be switched to the real server later.

## 2. Login request

`POST /api/Auth/login`  ·  `Content-Type: application/json`

```json
{
  "userName": "demo.patient",
  "password": "Demo@12345",
  "loginAs": "Patient"
}
```

| Field | Value |
|---|---|
| `userName` | The **"Patient ID" / "Caregiver ID"** field of the login screen (it is the account's username). |
| `password` | The password field. |
| `loginAs` | From the Patient / Caregiver toggle: `"Patient"` or `"Caregiver"`. |

Demo accounts (development data): `demo.patient`, `demo.caregiver` (password `Demo@12345`).

## 3. Success – 200

```json
{
  "success": true,
  "message": "Login successful.",
  "errorCode": null,
  "errors": [],
  "data": {
    "token": "eyJhbGciOi...",
    "expiration": "2026-11-29T22:50:00Z",
    "userId": "5d1c0a2e-0004-4c6b-9a10-000000000004",
    "userName": "demo.patient",
    "fullName": "Demo Patient",
    "email": "demo.patient@raqeeb.demo",
    "phoneNumber": null,
    "hospitalId": "d89a3988-...",
    "hospitalName": "RAQEEB Demo Hospital",
    "roles": ["Patient"],
    "patientId": "3f6c2b1a-0001-4d1e-8a00-000000000001"
  }
}
```

What to keep after login (store the token in **flutter_secure_storage**, never in plain SharedPreferences):

| Field | Used for |
|---|---|
| `token` | Send on every other request: header `Authorization: Bearer <token>` |
| `expiration` | UTC time the token stops working (7 days after login). |
| `patientId` | Patient accounts: every patient screen calls `/api/Patients/{patientId}/...` (overview, journal, appointments, labs…). Null for caregivers. |
| `fullName` (fallback `userName`) | "Good morning, …" on Home, name in Settings. |
| `hospitalName` | Clinic name in Settings. |
| `roles` | `["Patient"]` or `["Caregiver"]`. |

**Caregiver:** after login, call `GET /api/Patients` (with the token) to get the patient(s) they are assigned to, and use that patient's `id` as `patientId`.

## 4. Errors

Every error has the same shape: `{ "success": false, "errorCode": "...", "message": "...", "errors": [...] }`. Show `message` to the user.

| HTTP | errorCode | When | Suggested app text |
|---|---|---|---|
| 400 | `VALIDATION_ERROR` | Empty fields, or `loginAs` not Patient/Caregiver (see `errors[].field`) | Show under the field |
| 401 | `INVALID_CREDENTIALS` | Wrong ID / password, or the account is deactivated | "Invalid ID or password." |
| 403 | `ROLE_NOT_ALLOWED` | The account does not have the chosen role (e.g. caregiver toggle with a patient account, or a doctor account) | Use `message` |
| 403 | `PATIENT_PROFILE_MISSING` | Patient account exists but the hospital has not created the patient profile yet | Use `message` ("contact your hospital") |
| 429 | `ACCOUNT_LOCKED` | 5 wrong passwords in a row → locked for 5 minutes | "Too many attempts. Try again in 5 minutes." |

## 5. After login

- **Any later request returns 401** → the token expired or the account was deactivated: delete the stored token and go back to the Login screen.
- **Remember me:** keep the token in secure storage; it is valid for **7 days**. When it expires (any request returns 401), send the user to Login. A deactivated account is blocked immediately, even with a valid token.
- **Forgot password:** not available in the app yet – show "Please contact your hospital to reset your password." (admin password reset is planned on the backend).
- **Change password** (Settings, optional): `POST /api/Auth/change-password` with `{ "currentPassword": "...", "newPassword": "..." }` and the token.

## 6. Test it quickly

With the backend running on the `mobile` profile, from the PC:

```
curl -X POST http://localhost:5150/api/Auth/login -H "Content-Type: application/json" -d "{\"userName\":\"demo.patient\",\"password\":\"Demo@12345\",\"loginAs\":\"Patient\"}"
```
