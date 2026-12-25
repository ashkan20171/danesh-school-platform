# Architecture Notes

## Dependency direction
- Domain: entity models and domain vocabulary; no infrastructure dependencies.
- Application: request/response contracts and use-case boundaries.
- Infrastructure: EF Core persistence and SQL Server mapping.
- API: HTTP controllers, authentication, authorization, dependency wiring and Swagger.

## Security baseline
- Passwords are hashed with ASP.NET Core PasswordHasher.
- JWT access tokens are short-lived.
- Refresh tokens are random, stored as SHA-256 hashes and revoked when rotated.
- API endpoints use role authorization.
- Public contact payloads are validated and length-limited.
- CORS is restricted to configured development origins.

## Data model
SchoolUser, RefreshToken, Student, Teacher, Course, SchoolClass, Enrollment, AttendanceRecord, GradeRecord, NewsArticle, ContactRequest.

## Localization
The application uses `fa` as the default UI language. Course and News entities store Persian and English text separately. Date values are stored as DateOnly or UTC DateTime; localization/formatting belongs in clients.


## Multi-tenant data boundary (Phase 15)
Each authenticated request carries a signed `tenant_id` claim. `ITenantContext` supplies that value to `SchoolDbContext`; EF Core global query filters scope every `AuditableEntity` query, and `SaveChanges` assigns/validates tenant ownership. Workspace selection occurs at login using `tenantSlug`; refresh-token rotation restores the owning tenant before token issuance. Platform-wide tenant provisioning is restricted to the separate `PlatformAdmin` role. See `phase15-multi-tenant.md` for migration and remaining boundary limitations.
