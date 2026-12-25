# Danesh School Phase 14 Release Manifest

Version: 14.0.0
Base: Phase 13 project archive

## Delivered

- TOTP MFA enrollment/status/confirmation/disable endpoints and web setup UI.
- MFA challenge support in web and mobile login.
- TOTP replay protection by persisting the last accepted time-step.
- Data Protection encrypted MFA secrets with persistent key-ring configuration.
- EF Core audit interceptor and Admin-only audit browsing API/page.
- Login rate limit, security response headers, production startup secret validation.
- Liveness and readiness health endpoints.
- Production Dockerfiles, Nginx API proxy, production Compose stack and environment template.
- GitHub Actions CI for .NET, React and Expo config validation.
- SQL Server backup and restore PowerShell scripts.
- Phase 14 idempotent SQL migration and operational documentation.

## Database upgrade

For an existing Phase 13 database, back it up and apply `database/phase14-migration.sql` exactly once before starting the Phase 14 API. For a fresh database created from the current EF model, the new columns and table are created by `EnsureCreated`; do not run the incremental migration a second time.

## Validation performed in this packaging environment

- ZIP archive integrity check.
- JSON, XML project files and YAML structural parsing.
- TypeScript parser syntax check for JavaScript/JSX/TypeScript source.
- Local relative-import existence check.

.NET SDK, Docker Engine, SQL Server and installed npm dependencies were unavailable; no actual .NET build, Docker image build, React production build, Expo native build or database integration test is claimed.


## Phase 15 additions
- Multi-tenant SaaS foundation and tenant-aware authentication (`tenant_id`, `tenant_slug`).
- EF Core global tenant filters and write-time tenant ownership enforcement.
- Platform tenant console with school creation and first administrator provisioning.
- Tenant-level campus, academic year/term, organization unit and locale settings APIs/UI.
- Web and Expo mobile workspace slug sign-in.
- SQL Server upgrade script: `database/phase15-migration.sql`.
- Operational guide and smoke tests: `docs/phase15-multi-tenant.md`, `docs/phase15-smoke-tests.http`.
