# Phase 16 Release Manifest

**Release:** Danesh School Phase 16 — Advanced RBAC & Permission Management

## Included
- Tenant-scoped custom roles and role-permission assignments.
- Global permission catalog organized by module and action.
- User role assignments with optional branch scope and UTC expiry.
- API permission authorization filter returning 401/403 as appropriate.
- Protected user-management, analytics, audit, billing, exams, HR, resources, transport, report and report-session endpoints.
- Bilingual admin interface at `/admin/access-control` for role creation, permission selection, role activation, assignment inspection and revocation.
- Baseline system roles for school Admin, Staff and Teacher; existing Staff and Teacher accounts receive backward-compatible baseline assignments during seeding.
- SQL Server migration, smoke-test requests, architecture notes and release checklist.

## Database upgrade
Take a SQL Server backup, then apply `database/phase16-migration.sql` once to a Phase 15 database. Start the API to seed the permission catalog and baseline roles. A fresh database created from the Phase 16 EF model already contains the RBAC tables; do not apply the migration twice.

## Validation performed
- Frontend JavaScript/JSX syntax parsing with the installed TypeScript compiler.
- JSON and project XML parsing.
- New C# source delimiter sanity checks.
- ZIP integrity test.

## Not performed in this environment
No .NET SDK, SQL Server, Docker Engine, or installed npm dependencies were available. Therefore .NET compilation, database migration execution, API integration tests, React production build, and end-to-end authorization tests remain release gates.
