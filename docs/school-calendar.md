# Phase 9 — School Calendar

## Scope
- Bilingual academic calendar with Persian Jalali and English Gregorian date presentation.
- Events for academic activities, exams, parent meetings, holidays, school events and teacher schedules.
- Role-based event visibility and management.
- Calendar notifications are generated for published events using the existing notification center.
- Stimulsoft `calendar` report.

## API
- `GET /api/calendar?from=<UTC ISO>&to=<UTC ISO>` — published events visible to the authenticated role; range is limited to 400 days.
- `POST /api/calendar` — Admin/Staff can publish to configured audiences; Teacher can create Teacher-audience events.
- `PUT /api/calendar/{id}` — Admin/Staff; Teacher can edit their own Teacher-audience events.
- `DELETE /api/calendar/{id}` — Admin/Staff; Teacher can delete their own events.

## Database
Run `database/phase9-migration.sql` once against the Phase 8 database after taking a backup. Fresh databases created from the current EF model include the entity automatically.

## Time handling
The API stores UTC instants. The calendar converts instants to the browser's local timezone for display. Persian display uses `fa-IR` (Jalali calendar); English uses `en-GB` (Gregorian calendar). Inputs are converted to UTC before submission.

## Reporting
Open `/admin/reports/calendar` or `/portal/reports/calendar`. The report uses the existing Stimulsoft React viewer/session flow.
