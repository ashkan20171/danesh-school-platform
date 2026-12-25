# Stimulsoft Reporting

## Stack
- ASP.NET Core: `Stimulsoft.Reports.React` 2026.4.5
- React: `stimulsoft-viewer-react` 2026.4.5
- Rendering and data retrieval remain server-side.
- Fourteen report keys are built through Stimulsoft's report engine: student directory, attendance, grades, class enrollments, exam results, fees/payments, transportation, library loans, inventory, school calendar, employee directory, staff attendance, leave requests and payroll.

## Lifecycle
1. The authenticated client requests `POST /api/reports/session`.
2. The API issues a random short-lived session token tied to the current user ID and role.
3. React mounts `StimulsoftViewer` with a fixed report key and the session token.
4. The viewer calls the report controller's `InitViewer`, `GetReport` and `ViewerEvent` actions.
5. The controller resolves the user from the short-lived session and filters data on the server.
6. Stimulsoft renders the report. The viewer provides preview, print and supported export actions.

## Security
- Report keys are allowlisted; request values are never used as file paths.
- Report session values are hashed before being stored in the in-memory cache.
- Session TTL is five minutes sliding, with a 30-minute absolute maximum.
- Redact query strings for `/api/reports/*` in proxy and application access logs.
- The current in-memory session store is suitable for local/single-instance deployment. Use a distributed cache for multi-instance production.
- Do not expose raw student data in the React page or report-session creation response.

## License
Set `STIMULSOFT_LICENSE_KEY` as a secret/environment variable. Do not commit the license key. The evaluation build may display a trial watermark.

## Custom templates
The current report layouts are generated from code so the starter works without external `.mrt` files. For future visual customization, create `.mrt` templates in the Stimulsoft Designer and load them through a fixed report-key-to-file allowlist. Do not accept arbitrary template paths from the browser.
