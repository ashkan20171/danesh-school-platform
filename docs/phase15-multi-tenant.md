# Phase 15 — Multi-tenant SaaS foundation

## Scope delivered

- Introduced `Tenant` workspaces with a stable slug, status, default language, IANA time-zone identifier and ISO currency code.
- Added `TenantId` ownership to the shared auditable entity base. Existing Phase 14 records are assigned to tenant `1` (`danesh-school`).
- Added EF Core global query filters for every `AuditableEntity` and write-time tenant ownership enforcement in `SchoolDbContext`.
- Added tenant-aware JWT claims (`tenant_id`, `tenant_slug`) and workspace selection during web and mobile sign-in.
- Refresh-token rotation resolves the owning tenant before issuing a replacement token.
- Added platform-level tenant listing and tenant creation, including creation of the first school administrator and main campus.
- Added tenant-scoped campus, academic year, academic term and organizational unit endpoints.
- Added bilingual web management screens for platform tenant administration and tenant-level school settings.
- Added workspace slug input to the Expo mobile sign-in screen.
- Converted key business uniqueness indexes to tenant-scoped indexes.
- Kept Stimulsoft reporting as the reporting engine; report queries using the shared `SchoolDbContext` inherit tenant filters.

## Security model

Normal authenticated API requests derive the tenant from the signed JWT `tenant_id` claim. The client cannot change tenant ownership by sending a body or query-string `TenantId`. New auditable records are assigned the active tenant in `SaveChanges`; updates that attempt to change the tenant are rejected. EF global query filters scope reads, including related entity queries, to the active tenant.

Platform tenant APIs require the distinct `PlatformAdmin` role. Tenant administrators cannot call the platform tenant endpoints. The platform bootstrap account is optionally seeded from `SeedPlatformAdmin:Email` and `SeedPlatformAdmin:Password`; production startup requires these values and a 16+ character password.

## Existing database upgrade

1. Take a verified SQL Server backup.
2. Apply `database/phase15-migration.sql` once to the Phase 14 database.
3. Confirm tenant `1` exists with slug `danesh-school` and all existing auditable records have `TenantId = 1`.
4. Configure `SeedPlatformAdmin__Email` and `SeedPlatformAdmin__Password` in the secret store before starting the API. On startup, the seeder creates the platform account if it does not already exist.
5. Sign in with workspace slug `danesh-school` for the original school. New schools receive their own workspace slug and initial school administrator from the platform console.

Fresh databases created from the Phase 15 EF model include the new schema automatically. Do not run the SQL migration a second time on a fresh database.

## API endpoints

| Method | Endpoint | Access |
|---|---|---|
| POST | `/api/auth/login` | Public; accepts `tenantSlug` |
| GET | `/api/tenant/current` | Authenticated tenant member |
| GET/POST | `/api/tenant/branches` | Admin/Staff read; Admin write |
| GET/POST | `/api/tenant/academic-years` | Admin/Staff/Teacher read; Admin write |
| GET | `/api/tenant/academic-years/{id}/terms` | Admin/Staff/Teacher |
| POST | `/api/tenant/academic-years/{id}/terms` | Admin |
| PATCH | `/api/tenant/branches/{id}/status` | Admin |
| GET/POST | `/api/tenant/organization-units` | Admin/Staff read; Admin write |
| GET/POST | `/api/platform/tenants` | PlatformAdmin |

## Important boundaries / next hardening items

This phase establishes shared-database tenant isolation and the tenant-level workspace model. It does not yet implement tenant subscription billing, tenant-specific database-per-school deployment, a complete per-module permission policy engine, campus-level row scoping on every operational entity, tenant transfer tooling, or tenant deletion/retention workflows. Existing operational entities are tenant-scoped; the newly introduced branch dimension is currently managed as organizational metadata and must be wired into individual operational records before branch-level data partitioning is claimed. Review all raw SQL, background jobs, exports and external reporting integrations before production use. Avoid `IgnoreQueryFilters()` except for explicitly privileged tenant resolution/bootstrap flows.

## Smoke tests

See `phase15-smoke-tests.http`. Run these against a disposable database first. Confirm that tenant A cannot read or update tenant B records by changing route IDs, request payloads or workspace slugs after authentication.
