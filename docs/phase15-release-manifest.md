# Danesh School — Phase 15 release manifest

## Release
- Release: Phase 15 — Multi-tenant SaaS Foundation
- Base: Phase 14 production security and DevOps package
- Backend: ASP.NET Core Web API, .NET 10 target
- Database: SQL Server
- Web: React + Vite
- Mobile: React Native + Expo
- Reporting: Stimulsoft Reports (retained)

## Major additions
- Tenant entity, workspace slug, status and school-level locale settings.
- TenantId ownership on the shared auditable entity base.
- EF Core global query filters and SaveChanges tenant ownership guard.
- Tenant-aware JWT issuance and workspace-aware sign-in for web and mobile.
- Refresh-token tenant resolution and suspended-tenant request gate.
- PlatformAdmin role, seeded from secret configuration, with tenant list/create/suspend operations.
- Tenant provisioning creates a main campus and initial school administrator.
- Campus, academic year, academic term and organization unit management.
- Tenant-aware uniqueness indexes for key business identifiers.
- SQL Server Phase 15 migration and operational smoke-test instructions.

## Files of note
- `database/phase15-migration.sql`
- `backend/DaneshSchool.Infrastructure/Persistence/ITenantContext.cs`
- `backend/DaneshSchool.Infrastructure/Persistence/SchoolDbContext.cs`
- `backend/DaneshSchool.API/Controllers/TenantsController.cs`
- `backend/DaneshSchool.API/Controllers/AuthController.cs`
- `frontend/src/admin/AdminApp.jsx`
- `mobile/App.js`
- `docs/phase15-multi-tenant.md`
- `docs/phase15-smoke-tests.http`

## Validation performed
- ZIP archive integrity checked after packaging.
- JavaScript/JSX syntax transpilation check: 20 files, zero syntax diagnostics.
- JSON parsing: 8 files passed.
- XML project-file parsing: 4 files passed.
- YAML parsing: 3 files passed.
- Relative frontend/mobile imports: zero unresolved local imports.
- C# source brace-balance checks passed for all backend C# files.

## Not executed in this environment
- `dotnet build` / ASP.NET integration tests: .NET SDK unavailable.
- React production build / Expo native build: dependencies are not installed; no package installation attempted.
- SQL Server migration execution and cross-tenant integration tests: SQL Server runtime unavailable.
- Docker image builds: Docker Engine unavailable.

## Known follow-on work
See `docs/phase15-multi-tenant.md` for campus-level operational partitioning, full granular module/action permissions, subscription billing, tenant lifecycle and retention workflows, and external reporting/raw SQL review requirements.
