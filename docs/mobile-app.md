# Danesh School Mobile App — Phase 13

The `mobile/` workspace is an Expo / React Native companion app for the existing ASP.NET Core API. It is a separate native client; it does not replace the React web application.

## Included

- Email/password sign-in using `/api/auth/login`.
- Access and refresh tokens stored with `expo-secure-store`; access token refresh through `/api/auth/refresh` and refresh-token revocation on sign-out.
- Role-aware home and learning views for Parent, Student, Teacher, Staff, and Admin.
- Grades, attendance, classes, invoices, school transport, available exams, calendar events, notifications, and messages using existing authorization-scoped API endpoints.
- AI assistant chat through `/api/ai/chat`; the provider key remains on the API server.
- Expo push-token registration and revocation. Push tokens are associated with the authenticated user in `MobileDevices`.
- Push delivery through Expo Push Service for newly sent direct messages, published announcements, calendar events, and staff/admin broadcasts.
- Persian / English UI labels, RTL-aware layouts, and locale-aware date display.

## Requirements

- Node.js LTS and npm.
- Expo CLI through `npx expo`.
- Android Studio / Android SDK for Android emulator builds, or Xcode on macOS for iOS simulator/device builds.
- A reachable HTTPS deployment of the Danesh School API for physical devices.
- An Expo EAS project ID for remote push tokens and native release builds.

## Configure API URL

Copy `.env.example` to `.env` and set:

```env
EXPO_PUBLIC_API_BASE_URL=https://your-api.example.com/api
EAS_PROJECT_ID=your-eas-project-id
```

The default `https://localhost:7001/api` is suitable only when the API is reachable from the simulator host and the development certificate is trusted. On a physical phone, `localhost` means the phone itself; use a reachable HTTPS host or LAN address with a trusted certificate.

Update `mobile/app.json` / `mobile/app.config.js` with the actual EAS project ID before requesting push tokens. Do not commit API keys, production credentials, or signing secrets.

## Install and run

```powershell
cd mobile
npm install
npx expo start
```

Then use Expo Go for development where supported, or build a development client for native notification testing. For production builds, configure EAS credentials and run:

```powershell
npx eas build --platform android
npx eas build --platform ios
```

An iOS build/signing process requires macOS/EAS-managed credentials. Push notifications must be tested on a physical device; simulators do not provide the same push behavior.

## Backend database migration

Back up `DaneshSchoolDb`, then run `database/phase13-migration.sql` once. It creates `dbo.MobileDevices` with a unique Expo token index and a foreign key to `dbo.Users`.

## Push notification behavior

The mobile client asks for notification permission after sign-in. If permission is granted and an EAS project ID is configured, it obtains an Expo push token and registers it using `PUT /api/mobile/devices`. Sign-out revokes that device token through `DELETE /api/mobile/devices`.

The API sends Expo push messages for direct messages, published announcements, published calendar events, and the admin/staff endpoint `POST /api/mobile/push/broadcast`. Existing in-app notifications remain the source of truth. Expo push tickets are counted, but delivery receipts, invalid-token cleanup, retries, and a durable outbox are not yet implemented; production operations should add those before relying on push delivery for critical notices.

Broadcast request example:

```json
{
  "title": "School notice",
  "body": "The school schedule has been updated.",
  "targetRole": "Parent",
  "targetUrl": "/portal/calendar"
}
```

Only Admin and Staff may send broadcasts. Supported target roles are `All`, `Admin`, `Staff`, `Teacher`, `Student`, and `Parent`.

## Security notes

- Do not embed API keys in the mobile bundle. AI provider credentials remain server-side.
- Refresh tokens are stored using the platform secure storage API.
- All school data is loaded through existing JWT-protected APIs and their role/relationship checks.
- Push payloads contain a short title/body and a target route, not grades, health data, payroll data, or other sensitive student records.
- Use HTTPS in production, rotate JWT signing secrets, and configure API CORS / network policy for the deployed web and mobile clients.

## Validation status

Source files and configuration were reviewed structurally. A native Android/iOS build, device sign-in, SQL Server migration execution, and end-to-end Expo push delivery require the local SDKs, a reachable API, EAS credentials, and physical-device testing; they are not certified by archive generation alone.
