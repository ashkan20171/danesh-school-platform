# Release checklist

- [ ] Replace the development JWT key with a randomly generated secret (at least 64 bytes).
- [ ] Replace the seed admin credentials and rotate the admin password.
- [ ] Configure production SQL Server connection string through secret storage.
- [ ] Configure production CORS origins.
- [ ] Configure HTTPS and reverse proxy headers.
- [ ] Introduce EF Core migrations and automated database backup.
- [ ] Add rate limiting, email verification, password recovery and MFA policy.
- [ ] Add audit logging and data retention/privacy policy.
- [ ] Complete Parent/Student self-service access with explicit relationship checks.
- [ ] Restrict teacher access to assigned classes only.
- [ ] Add automated unit and integration tests.
- [ ] Run `dotnet build -c Release`, `dotnet test`, and `npm run build`.
- [ ] Replace all sample contact details, school metrics, teacher names and sample news.
- [ ] Configure canonical domain, sitemap and robots for the production website.

- [ ] Apply `database/phase3-migration.sql` to an existing Phase 2 database before starting Phase 3.
- [ ] Set `STIMULSOFT_LICENSE_KEY` using secret storage; never commit the license.
- [ ] Confirm Stimulsoft package versions match on NuGet and npm.
- [ ] Configure reverse-proxy logs to redact `session` query values for `/api/reports/*`.
- [ ] Create and verify Student, Teacher and Parent profile links.
- [ ] Verify parent can see only linked children; student only self; teacher only assigned classes.
- [ ] Verify the Stimulsoft reports and their PDF/Excel exports against production-like data.

## Phase 4 — Online examinations
- [ ] Apply `database/phase4-migration.sql` to an existing Phase 2/3 SQL Server database after backup.
- [ ] Verify Admin/Staff and Teacher exam creation; verify teachers cannot access another teacher's class.
- [ ] Create a Draft exam, add choice and essay questions, then publish.
- [ ] Verify students outside the assigned class cannot start the exam.
- [ ] Verify attempt limits, availability windows and duration enforcement.
- [ ] Verify answer keys are never returned in student payloads.
- [ ] Verify single-choice auto-grading and teacher essay grading.
- [ ] Verify Student, Parent and Teacher result scoping.
- [ ] Verify `exam-results` in Stimulsoft Viewer with the configured license.


## Phase 5 finance release checks
- [ ] Back up SQL Server and apply `database/phase5-migration.sql` after earlier phase migrations.
- [ ] Verify currency-grouped dashboard totals for EUR, USD and IRR independently.
- [ ] Verify invoice creation rejects inactive/unknown students, invalid dates, currencies and line values.
- [ ] Verify partial payments, full settlement, overpayment rejection and duplicate receipt/reference rejection.
- [ ] Verify cancellation is blocked after a confirmed payment.
- [ ] Verify Student and Parent accounts cannot retrieve another student's invoices by changing query parameters.
- [ ] Verify the Stimulsoft `fees` report respects the same student relationship scope.
- [ ] Integrate and test a real payment provider separately before advertising online card payments.

## Phase 6 transportation checks

- [ ] Back up the Phase 5 SQL Server database and execute `database/phase6-migration.sql` once.
- [ ] Verify unique vehicle plate numbers and seat-capacity validation.
- [ ] Verify route stop sequence uniqueness and strict `HH:mm` pickup times.
- [ ] Verify an assignment rejects a stop that belongs to another route.
- [ ] Verify date-overlapping active assignments for one student are rejected.
- [ ] Verify route capacity is enforced for overlapping assignment date ranges.
- [ ] Verify duplicate route/date/direction trips are rejected.
- [ ] Verify trip transitions and terminal states (`Completed`, `Cancelled`).
- [ ] Verify Parent and Student accounts only see linked active transport assignments and their route's recent trips.
- [ ] Verify the `transport` Stimulsoft report is scoped to the user's visible students.
- [ ] Verify all pages at mobile/tablet/desktop widths and in both RTL/LTR modes.
- [ ] Run `dotnet build DaneshSchool.sln` and `npm run build` in an environment with the .NET 10 SDK and installed npm dependencies.


## Phase 9 — Calendar
- [ ] Back up the Phase 8 database.
- [ ] Run `database/phase9-migration.sql` once.
- [ ] Verify `GET /api/calendar` returns only published events for the signed-in role.
- [ ] Verify Admin/Staff event creation and audience selection.
- [ ] Verify Teacher can create and edit only Teacher-audience events they own.
- [ ] Verify published events create notifications for the selected audience.
- [ ] Verify Persian Jalali and English Gregorian calendar display.
- [ ] Verify Stimulsoft calendar report with the configured license.
- [ ] Run .NET and frontend production builds before deployment.


## Phase 10 — HR & Payroll
- [ ] Back up Phase 9 SQL Server database and execute `database/phase10-migration.sql`.
- [ ] Link each employee profile to an active Staff/Teacher account; verify unique employee numbers.
- [ ] Record and review attendance and overlapping leave requests.
- [ ] Generate a draft payroll for a test month; verify currency-specific amounts, allowances and deductions.
- [ ] Approve the draft, mark test slips paid, and verify employee self-service visibility.
- [ ] Validate HR and payroll Stimulsoft reports and role restrictions.
- [ ] Configure jurisdiction-specific tax/social-insurance/payroll rules before real payroll use.

## Phase 11 analytics checks
- [ ] Verify `/api/analytics/*` is accessible only to Admin and Staff.
- [ ] Confirm financial totals remain grouped by currency (never aggregate EUR, USD, and IRR together).
- [ ] Validate academic averages against source grades and assessment maximum scores.
- [ ] Review the 60% academic and 10% absence thresholds with school leadership before operational use.
- [ ] Confirm the rules-based assistant evidence matches the underlying records.
- [ ] Open all four analytics reports in the Stimulsoft Viewer.
- [ ] If desired, back up SQL Server and run `database/phase11-migration.sql` once.


## Phase 12 — AI assistant release checks
- [ ] Apply `database/phase12-migration.sql` to the Phase 11 database.
- [ ] Configure the AI provider key only in the API server environment.
- [ ] Verify `GET /api/ai/status` never returns a secret.
- [ ] Verify role-scoped context for Admin, Staff, Teacher, Parent and Student test accounts.
- [ ] Verify chat rate limit (10 requests per minute per authenticated user).
- [ ] Verify provider errors do not expose response bodies or API keys.
- [ ] Review provider data retention and school/guardian approvals before enabling for minors.
- [ ] Verify Stimulsoft `ai-usage` report is available to Admin/Staff only.


## Phase 14 production gates

- [ ] Apply `database/phase14-migration.sql` after verified backup when upgrading a Phase 13 database.
- [ ] Set unique production JWT, SQL Server and initial admin secrets; confirm no development defaults remain.
- [ ] Persist and back up the ASP.NET Core Data Protection key ring.
- [ ] Enroll MFA for administrators and verify login challenge on web and mobile.
- [ ] Verify audit entries and administrator-only audit endpoint.
- [ ] Verify `/health/live` and `/health/ready` behind the reverse proxy.
- [ ] Deploy behind TLS termination; keep SQL Server and API private.
- [ ] Execute a database backup, verify it, and perform a restore drill in a staging environment.
- [ ] Run GitHub Actions CI and separate native Android/iOS release builds.
- [ ] Define retention, privacy, incident response, monitoring and restore objectives before production launch.

## Phase 15 — Multi-tenant release gates
- [ ] Back up the Phase 14 SQL Server database and apply `database/phase15-migration.sql` exactly once.
- [ ] Verify all legacy rows are assigned to tenant 1 (`danesh-school`).
- [ ] Configure platform administrator secrets; never commit them to source control.
- [ ] Verify workspace-specific login, refresh-token rotation and logout.
- [ ] Verify tenant A cannot read or mutate tenant B data through API IDs or payloads.
- [ ] Verify Stimulsoft reports and exports run with the authenticated tenant context.
- [ ] Verify branch/year/unit management and timezone/currency settings.
- [ ] Review remaining boundaries documented in `docs/phase15-multi-tenant.md` before production rollout.


## Phase 16 — RBAC release gates
- [ ] Apply Phase 16 migration to a backed-up Phase 15 database.
- [ ] Verify permission catalog seeding and system role creation.
- [ ] Verify 401 for anonymous callers and 403 for authenticated callers without a permission grant.
- [ ] Verify tenant isolation for roles, grants, and assignments.
- [ ] Verify branch-scoped grants require a matching branch context and expired grants are rejected.
- [ ] Review remaining controllers for action-specific permission gates before production rollout.


## Phase 17 SaaS billing gates
- [ ] Select and integrate a payment provider; verify signed webhooks and idempotency.
- [ ] Configure jurisdiction-specific VAT/tax rules and compliant invoice numbering/PDF.
- [ ] Add centralized entitlement enforcement to student, user, branch and feature write paths.
- [ ] Define grace periods, renewal jobs, cancellation, refund and data-export behavior.
- [ ] Test cross-tenant invoice/payment isolation and platform reconciliation against SQL Server.



## Phase 21 — Personalized Learning & AI Tutor release gates
- [ ] Back up the Phase 20 SQL Server database and apply `database/phase21-migration.sql` exactly once; do not re-run against a fresh EF-created database.
- [ ] Verify Student access is limited to their own workspace, exercise and submission.
- [ ] Verify Parent access is limited to linked children and parents cannot submit work as the student.
- [ ] Verify Teacher plan creation and submission review are limited to assigned-class students.
- [ ] Verify pending learning material is excluded from tutor context until Admin approval.
- [ ] Verify tutor chat and exercise generation rate limits, payload limits, and provider error handling.
- [ ] Verify generated practice exposes no answer key and only teachers assign official scores.
- [ ] Review provider data-processing terms, retention, parental notices/consent and local student privacy requirements.
- [ ] Run .NET 10 backend build/integration tests, frontend production build, Expo validation and cross-tenant authorization tests.
