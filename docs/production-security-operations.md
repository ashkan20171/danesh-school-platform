# Phase 14 — Production Security & Operations

## Security changes

- Time-based one-time password MFA (RFC 6238, 6 digits, ±1 time-step, one-time-step replay prevention) can be checked at `GET /api/auth/mfa/status`, enrolled at `POST /api/auth/mfa/enroll`, confirmed at `/confirm`, and disabled at `/disable`. The secret is protected using ASP.NET Core Data Protection. Keep the Data Protection key ring persistent and backed up; losing it prevents decrypting enrolled MFA secrets.
- Login requires `mfaCode` after MFA is enabled. Both web and mobile login forms accept the code.
- Login is rate-limited to 5 attempts per IP per 5 minutes. AI chat retains its own user-scoped limit.
- EF Core SaveChanges audit interceptor records entity/action/key/changed property names, actor, request metadata and trace id. It intentionally does not store field values or property names containing password/token/secret. Admin can query `/api/admin/audit?page=1&pageSize=50` and view `/admin/audit`.
- Standard security headers and liveness/readiness endpoints are enabled. `/health/live` does not depend on SQL Server; `/health/ready` checks database connectivity.
- Production startup rejects placeholder JWT signing keys and requires a separately supplied `SeedAdmin__Password` environment secret.

## MFA enrollment

1. Sign in, open `/admin/security` (or call the endpoints from an authenticated client).
2. Start enrollment by confirming your current password. Copy the returned secret into an authenticator app.
3. Submit the current 6-digit code to confirm.
4. On next login, provide email, password and `mfaCode`.

This phase does not implement recovery codes, email/SMS MFA, or organization-wide forced MFA. Users who lose their authenticator need an administrator-assisted recovery procedure before production rollout.

## Development seed account

The local launch scripts prompt for `SeedAdmin__Password` and the SQL Server SA password. If you run the API manually without setting the initial admin secret, the current seeder still has its legacy development fallback `ChangeMe!2026` for `admin@danesh.local`; change it immediately and never use this fallback in production. Production startup requires the `SeedAdmin__Password` environment secret.

## Production deployment

1. Copy `.env.production.example` to `.env.production` and replace every sample value with unique secrets.
2. Run `docker compose --env-file .env.production -f docker-compose.production.yml up -d --build`.
3. Apply the phase 14 SQL migration to an existing Phase 13 database before starting the new API. For a fresh database, review the SQL schema/bootstrap procedure and run the initial schema creation first.
4. Put the web service behind a TLS-terminating reverse proxy/load balancer. Do not expose SQL Server or the API port publicly.
5. Keep `danesh_protection_keys` persistent and back it up with restricted access. Keep database and application secrets out of source control.
6. Configure a real SMTP/Push/AI provider separately and validate data processing agreements and privacy requirements.

The included Compose stack is a deployment baseline, not a complete high-availability architecture. Use managed SQL backups, external secret management, centralized logs, monitoring/alerting, vulnerability scanning, and tested restore drills for production.

## Backup and restore

Set `MSSQL_SA_PASSWORD` in the shell, then run `scripts/backup-sqlserver.ps1`. It creates a compressed, checksummed backup and executes `RESTORE VERIFYONLY` before copying the file to the host. Store the resulting backup off-host and encrypted.

Restore with `scripts/restore-sqlserver.ps1 -BackupFile <path>`. The script requires typing an explicit confirmation because restore replaces the target database. Perform restore drills in a non-production environment first.

## Health checks

- `GET /health/live`: process liveness.
- `GET /health/ready`: readiness including SQL Server connectivity.

## CI

GitHub Actions runs .NET restore/build, React install/build, and Expo configuration validation. Native Android/iOS signing and EAS builds remain release tasks requiring platform credentials.
