# Phase 8 — Communications

## Included
- Authenticated notification inbox, per-user ownership checks, and read receipts.
- Direct user-to-user messages, inbox/sent views, and read receipts.
- Bilingual announcements (Persian and English) published by Admin/Staff and targeted to All or a single role.
- Publishing an announcement creates an in-app notification for each active user in its audience.
- Sending a direct message creates an in-app notification for its recipient.
- Admin workspace: `/admin/communications`; all authenticated portal roles: `/portal/communications`.

## API
- `GET /api/communications/notifications`
- `POST /api/communications/notifications/{id}/read`
- `GET /api/communications/messages`
- `GET /api/communications/contacts`
- `POST /api/communications/messages`
- `POST /api/communications/messages/{id}/read`
- `GET /api/communications/announcements`
- `POST /api/communications/announcements` (Admin/Staff)

All endpoints require JWT authentication. Notification and message reads are scoped to the current user. Only Admin and Staff may publish announcements. The current delivery channel is in-app only; email, SMS, browser push, calendar scheduling, and automated attendance/grade/fee event rules are not enabled in this phase.

## Database upgrade
Back up `DaneshSchoolDb`, then execute `database/phase8-migration.sql` once after the Phase 7 migration.

## Operational notes
- The application stores message and announcement content in SQL Server. Apply the organization's retention and privacy policy before production use.
- `GET /contacts` returns active account names and roles to authenticated users to support direct messaging. For stricter deployments, replace it with a relationship-aware directory policy.
- For high-volume announcements, replace per-recipient notification inserts with a queued fan-out worker and add pagination/retention jobs.
