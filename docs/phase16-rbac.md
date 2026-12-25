# Phase 16 — Advanced RBAC

## Capabilities
- Tenant-scoped custom roles (`AccessRoles`).
- Global permission catalog (`AccessPermissions`) with module/action codes.
- Role-to-permission matrix (`AccessRolePermissions`).
- User role assignments scoped to a tenant or a branch, with optional UTC expiry (`UserRoleAssignments`).
- API permission filter `PermissionAuthorizeAttribute`; unauthenticated callers receive 401 and authenticated callers without a grant receive 403.
- The school `Admin` and `PlatformAdmin` roles retain the administrative bypass. Custom roles are evaluated for non-admin accounts. Existing Staff and Teacher accounts in the original tenant receive baseline system roles during seeding to preserve their established module access.
- User management endpoints are protected by `users.view`, `users.create`, and `users.manage`. Analytics, audit, finance, exams, HR, resources, transport, and reports have module-level gates.

## Upgrade
1. Back up SQL Server.
2. Apply `database/phase16-migration.sql` once to an existing Phase 15 database.
3. Start the API. `DbSeeder` inserts the permission catalog and the system school-admin role.
4. Sign in as a school Admin and open `/admin/access-control`.
5. Create custom roles, select permissions, and assign roles to users.

Fresh databases created from the Phase 16 EF model create the tables through `EnsureCreated`; do not run the migration again on those databases.

## Branch scope behavior
A tenant-wide assignment (`BranchId = null`) grants the permission across the tenant. A branch-scoped assignment only grants access when the request includes the matching `branchId` route value or query parameter. Endpoints that do not yet expose branch context should use tenant-wide grants; branch-scoped authorization must be wired into each such endpoint before relying on it for branch-level data isolation. This is authorization scope, not a substitute for the Phase 15 tenant query filters.

## Important implementation boundary
The permission catalog and filters establish the RBAC engine and gate the listed API modules. Existing endpoint-specific role checks or public routes elsewhere in the application remain in place; before assigning non-admin users broader permissions, review each controller's endpoint semantics and add action-specific permission codes (for example `*.manage`, `*.create`, `*.export`) where needed. Admin UI visibility alone is never treated as an authorization control.
