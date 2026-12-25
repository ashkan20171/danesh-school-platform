# Phase 6 — School transportation

## Scope

Phase 6 adds fleet and school-bus operations to Danesh School:

- Vehicle register with unique plate number and seat capacity.
- Routes with driver contact details and ordered stops/pickup times.
- Date-bounded student-to-route/stop assignments.
- Capacity validation and prevention of overlapping active assignments for one student.
- Daily pickup/drop-off trip scheduling and controlled status transitions (`Planned` → `InProgress` → `Completed`, or `Cancelled`).
- Parent/student portal view restricted to the authenticated student's linked records.
- Stimulsoft `transport` report, scoped using the same student visibility rules as the other reports.

## Migration

Back up the Phase 5 database, then execute `database/phase6-migration.sql` once against `DaneshSchoolDb`. Do not run it against an empty database that has already been created from the latest EF model. The script is guarded with `OBJECT_ID` checks and can be re-run safely for existing objects.

## API

All routes below are under `/api/transport` and require a bearer token.

| Method | Path | Roles | Purpose |
|---|---|---|---|
| GET | `/overview` | Admin, Staff | Fleet, route, assignment and daily trip counts |
| GET/POST | `/vehicles` | Admin, Staff | List and create vehicles |
| GET/POST | `/routes` | Admin, Staff | List and create routes with stops |
| GET | `/students` | Admin, Staff | Active student choices |
| GET/POST | `/assignments` | Admin, Staff | List and create student transport assignments |
| GET | `/trips?date=YYYY-MM-DD` | Admin, Staff | List daily trips |
| POST | `/trips` | Admin, Staff | Schedule pickup/drop-off trip |
| PATCH | `/trips/{id}/status` | Admin, Staff | Update trip status |
| GET | `/my` | Parent, Student | View only linked active assignment and route trip status |

## Operational notes

- Stop text in the admin UI uses one line per stop: `Stop name|HH:mm|Optional address`.
- Driver details are maintained as route contact information in this phase; driver login, GPS tracking, live map location and push notifications are not included.
- Trip status is an operational status manually updated by authorized school staff. It is not a real-time GPS feed.
- Capacity is checked against assignments whose date ranges overlap the requested assignment period. If the school changes a vehicle's capacity, review existing assignments before making further assignments.
- All report output is generated through Stimulsoft. Configure `STIMULSOFT_LICENSE_KEY` as documented in `docs/reporting.md` to avoid trial limitations/watermarks.
