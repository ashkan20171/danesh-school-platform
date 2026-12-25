# Danesh School — Phase 13

سامانه یکپارچه مدرسه دانش؛ شامل Backend مبتنی بر ASP.NET Core 10، پایگاه داده SQL Server، API مستقل برای وب و موبایل و پنل مدیریتی React دوزبانه است. این بسته نسخه تجمیعی فازهای توسعه تا فاز سیزدهم است.

## پشته فنی
- Web Frontend: React 19 + Vite 7
- Mobile: Expo SDK 54 + React Native 0.81
- Backend: ASP.NET Core 10 Web API
- Architecture: Domain / Application / Infrastructure / API
- Database: Microsoft SQL Server 2022 + Entity Framework Core 10
- Authentication: JWT access token (15 دقیقه) + rotating refresh token (14 روز)
- API docs: Swagger / OpenAPI
- UI language: فارسی پیش‌فرض + English در پنل مدیریت؛ داده‌های Course و News دارای فیلدهای فارسی و انگلیسی هستند.

## پیش‌نیازها
- .NET 10 SDK
- Node.js 20+
- Docker Desktop و Docker Compose (برای اجرای SQL Server)
- Visual Studio 2022 نسخه به‌روز با پشتیبانی .NET 10، یا Visual Studio Code

## راه‌اندازی سریع در Windows
1. Docker Desktop را اجرا کنید.
2. در ریشه پروژه PowerShell باز کنید و اجرا کنید:
   ```powershell
   .\scripts\start-dev.ps1
   ```
3. آدرس‌ها:
   - وب‌سایت: http://localhost:5173
   - پنل مدیریت: http://localhost:5173/admin
   - پنل والدین/دانش‌آموز/معلم: http://localhost:5173/portal
   - Swagger: https://localhost:7001/swagger
   - Health: https://localhost:7001/health

## راه‌اندازی دستی
### 1) SQL Server
```powershell
docker compose up -d sqlserver
```
یا connection string را در `backend/DaneshSchool.API/appsettings.Development.json` برای SQL Server نصب‌شده خودتان تنظیم کنید.

### 2) Backend
```powershell
dotnet restore DaneshSchool.sln
dotnet run --project backend/DaneshSchool.API/DaneshSchool.API.csproj --launch-profile DaneshSchool.API
```
در اولین اجرا، دیتابیس و داده‌های اولیه با `EnsureCreated` ساخته می‌شوند. در محیط توسعه ممکن است لازم باشد گواهی HTTPS را اعتماد کنید:
```powershell
dotnet dev-certs https --trust
```

### 3) Frontend
```powershell
cd frontend
Copy-Item .env.example .env
npm install
npm run dev
```
مقدار `VITE_API_BASE_URL` را در صورت تغییر آدرس API تنظیم کنید.

## ورود اولیه پنل مدیریت
- Email: `admin@danesh.local`
- Password: `ChangeMe!2026`

این حساب فقط برای توسعه و نمایش اولیه است. قبل از استفاده واقعی، مقدار `SeedAdmin:Email` و `SeedAdmin:Password` و کلید JWT را با متغیرهای محیطی امن جایگزین کنید. رمز پیش‌فرض را در محیط عملیاتی استفاده نکنید. دسترسی اولیه فقط برای مدیر سامانه است.

## قابلیت‌های فاز دوم
- احراز هویت و صدور JWT، refresh token چرخشی و خروج
- نقش‌های پایه Admin، Staff، Teacher، Student و Parent
- داشبورد مدیریتی با آمار اصلی
- پرونده دانش‌آموزان: فهرست، جست‌وجو، ایجاد، ویرایش و غیرفعال‌سازی
- مدیریت پایه معلمان و کلاس‌ها
- ثبت‌نام دانش‌آموز در کلاس با کنترل ظرفیت و جلوگیری از ثبت تکراری
- ثبت حضور و غیاب با جلوگیری از رکورد تکراری برای یک روز
- ثبت نمره با اعتبارسنجی محدوده
- دوره‌ها و اخبار عمومی؛ ساخت خبر دوزبانه
- ثبت درخواست تماس عمومی و پیگیری وضعیت درخواست در پنل API
- Swagger، Health Check، CORS محدود به originهای توسعه و مدیریت خطای عمومی
- API مستقل از UI و مناسب برای مصرف اپلیکیشن موبایل

## API endpoints
| Method | Endpoint | دسترسی |
|---|---|---|
| POST | `/api/auth/login` | عمومی |
| POST | `/api/auth/refresh` | عمومی با refresh token |
| POST | `/api/auth/logout` | کاربر واردشده |
| POST | `/api/auth/change-password` | کاربر واردشده |
| POST | `/api/auth/users` | فقط Admin |
| GET | `/api/public/courses` | عمومی |
| GET/POST/PUT | `/api/courses` | GET: Admin, Staff؛ تغییرات: Admin |
| GET | `/api/public/news` | عمومی |
| POST | `/api/public/contact` | عمومی |
| GET | `/api/dashboard/summary` | Admin, Staff |
| GET/POST/PUT/DELETE | `/api/students` | Admin, Staff؛ حذف نرم فقط Admin |
| GET/POST | `/api/teachers` | GET: Admin, Staff؛ POST: Admin |
| GET/POST | `/api/classes` | GET: Admin, Staff؛ POST: Admin |
| GET/POST | `/api/enrollments` | Admin, Staff |
| POST | `/api/attendance` | Admin, Staff |
| POST | `/api/grades` | Admin, Staff |
| GET | `/api/contacts` | Admin, Staff |
| PATCH | `/api/contacts/{id}/status` | Admin, Staff |
| POST | `/api/news` | Admin |

## ساختار Solution
```text
DaneshSchool.sln
backend/
  DaneshSchool.Domain/
  DaneshSchool.Application/
  DaneshSchool.Infrastructure/
  DaneshSchool.API/
frontend/
  src/admin/
  src/services/
database/
scripts/
docs/
```

## نکات مهم پیش از Production
1. مقدارهای توسعه‌ای SQL Server، حساب مدیر و JWT را از appsettings خارج کرده و در Secret Manager یا Environment Variables نگهداری کنید.
2. در این نسخه ساخت اولیه دیتابیس با `EnsureCreated` انجام می‌شود تا اجرای نخست ساده باشد. برای انتشار و تغییرات بعدی، به EF Core Migrations مهاجرت کنید؛ `EnsureCreated` و Migrations را در یک دیتابیس با هم مخلوط نکنید.
3. محدودسازی نرخ (Rate limiting)، ایمیل تأییدشده، بازیابی رمز، MFA، ثبت Audit Log، سیاست نگهداری اطلاعات و بکاپ SQL باید پیش از بهره‌برداری عمومی اضافه و پیکربندی شوند.
4. نقش‌ها در توکن پیاده‌سازی شده‌اند؛ تفکیک داده‌ای والد/فرزند و محدودیت معلم به کلاس‌های خودش، نیازمند تکمیل policy و رابطه‌های دامنه در فاز بعد است.
5. برای تکمیل دوزبانگی سایت عمومی، ترجمه تمام محتوای بازاریابی و مسیرهای مستقل SEO فارسی/انگلیسی باید مرحله‌ای تکمیل شوند. پنل مدیریتی در این فاز هر دو زبان را دارد و API برای Course/News محتوای دوزبانه نگهداری می‌کند.
6. اطلاعات تماس، آمار، اسامی معلمان و ادعاهای محتوایی نسخه اولیه نمونه‌اند؛ پیش از انتشار با اطلاعات تأییدشده مدرسه جایگزین شوند.
7. این بسته در محیط حاضر به دلیل نبود .NET SDK و SQL Server قابل Build و اجرای انتهابه‌انتها نبود؛ قبل از استقرار، `dotnet build`، تست API، و `npm run build` را در محیط دارای پیش‌نیاز اجرا کنید.

## Build
```powershell
dotnet build DaneshSchool.sln -c Release
cd frontend
npm run build
```


---

# Phase 3 — Role-based portals & Stimulsoft reporting

## What is new
- Central user administration for Admin, Staff, Teacher, Student and Parent accounts.
- Profile linking: student account ↔ student record, teacher account ↔ teacher profile, parent account ↔ one or more student records.
- Parent and student data access is restricted to linked student records.
- Teacher data access is restricted to classes assigned to the teacher profile.
- Dedicated portal APIs for own classes, linked students, grades and attendance.
- Four Stimulsoft-powered reports: student directory, attendance, grades and class enrollments.
- React Stimulsoft Viewer with print/export actions supplied by the Stimulsoft viewer.
- Short-lived (5-minute) in-memory report-session tokens for the viewer's multi-request lifecycle. These tokens are scoped to the signed-in user's ID and role; the viewer callbacks do not receive the long-lived access token.
- Stimulsoft license key is read from `STIMULSOFT_LICENSE_KEY`; never commit a license key.

## Stimulsoft packages
The server uses `Stimulsoft.Reports.React` and the client uses `stimulsoft-viewer-react`. Keep their versions aligned (currently pinned to `2026.4.5` in this starter). The report data is queried on the server and registered into Stimulsoft's report dictionary; the report layout is assembled using the Stimulsoft report engine. No report rows are sent to the browser as a separate JSON dataset.

Official integration guide: https://docs.stimulsoft.com/Developer-FAQ/Stimulsoft_Reports_REACT_FAQ

Without a license key, the Stimulsoft evaluation build displays its trial watermark. Add the key as an environment variable or secret:
```powershell
$env:STIMULSOFT_LICENSE_KEY = "your-license-key"
dotnet run --project backend/DaneshSchool.API/DaneshSchool.API.csproj
```

## Reports
After signing in, open the Reporting Center in the admin workspace:
- `/admin/reports/students`
- `/admin/reports/attendance`
- `/admin/reports/grades`
- `/admin/reports/enrollments`
- `/portal` (Parent, Student and Teacher role landing page)

The viewer supports interactive preview and its own print/export UI. Available export formats depend on the Stimulsoft package/license.

## Role and profile provisioning
1. Create a student or teacher record first in the relevant data module/API.
2. In Admin → User accounts, create a matching role account and supply the related profile ID for Student, Parent or Teacher.
3. Parent accounts may be linked to multiple students by using `POST /api/users/{userId}/guardians/{studentId}`.
4. Assign teacher profiles to classes through the existing `TeacherId` field on a class.

## New portal endpoints
| Method | Endpoint | Access |
|---|---|---|
| GET | `/api/portal/profile` | Any signed-in user |
| GET | `/api/portal/my-student` | Student |
| GET | `/api/portal/my-students` | Parent, Admin, Staff |
| GET | `/api/portal/my-classes` | Teacher, Admin, Staff |
| GET | `/api/portal/students/{id}/grades` | Student/Parent only for linked student; Teacher for assigned class; Admin/Staff |
| GET | `/api/portal/students/{id}/attendance` | Same scoped access |
| GET/POST/PATCH | `/api/users` | Admin only |
| POST | `/api/reports/session` | Any signed-in user |
| POST viewer callbacks | `/api/reports/{reportKey}/{action}` | Short-lived report session |

## Existing database upgrade
Phase 2 used `EnsureCreated`, which does not alter an existing database when the model changes. If you already ran Phase 2, stop the API and execute `database/phase3-migration.sql` once against `DaneshSchoolDb` before starting Phase 3. For a brand-new database, the updated model creates the new tables and columns automatically.

For a production deployment, replace the development `EnsureCreated` approach with EF Core migrations and a controlled migration deployment. Back up the database before applying schema changes.

## Security notes
- Report session tokens are short-lived and scoped. They are sent in the viewer callback URL because the Stimulsoft React viewer owns its callback requests; configure reverse-proxy/access logs to redact query-string values on `/api/reports/*`.
- Parent and student scope is enforced server-side and must not be inferred from UI state.
- Teacher grade entry is limited to students enrolled in classes assigned to that teacher.
- Account provisioning requires an Admin role; passwords are hashed with ASP.NET Core PasswordHasher.
- Add rate limiting, audit events, password reset/MFA, notification and production secret rotation before go-live.

## Phase 4 — Online examinations and academic results

Phase 4 adds an online examination workflow on the existing ASP.NET Core 10 + SQL Server backend and React frontend:

- Exam creation with bilingual titles, course/class assignment, UTC availability window, duration, attempt limit and maximum score.
- Draft → Published lifecycle; published exams are read-only for question authoring.
- Single-choice questions with server-side answer validation and automatic grading, plus essay questions requiring teacher review.
- Student exam availability is restricted to active enrollments in the assigned class. Attempt limits and time windows are enforced by the API.
- Teachers can only create/manage exams for their own classes and manually grade essay answers for those classes.
- Student/parent/teacher result access is scoped to the relevant student/class relationship.
- Exam-results report is rendered through the existing Stimulsoft React Viewer alongside the other school reports.

### Phase 4 database update

For an existing Phase 2/3 database, execute `database/phase4-migration.sql` once against `DaneshSchoolDb` after Phase 3 migration. A fresh database created from the current EF model includes the Phase 4 tables automatically. Back up the database before applying SQL changes.

### Exam API overview

- `GET /api/exams` and `GET /api/exams/options` — staff/teacher management views.
- `POST /api/exams`, `POST /api/exams/{id}/questions`, `PATCH /api/exams/{id}/publish` — exam authoring and publishing.
- `GET /api/exams/available`, `POST /api/exams/{id}/attempts`, `POST /api/exams/attempts/{id}/submit` — student assessment flow.
- `GET /api/exams/{id}/results`, `GET /api/exams/attempts/{id}/answers`, `PATCH /api/exams/attempts/{id}/answers/{answerId}/grade` — result review and essay grading.
- `GET /api/exams/attempts/{id}/result` — relationship-scoped result view.

All report outputs, including `exam-results`, continue to use Stimulsoft Reports. Configure `STIMULSOFT_LICENSE_KEY` on the API host; without a production license, trial restrictions/watermarks may apply.

See `docs/examinations.md` for the detailed workflow and `docs/api-smoke-tests.http` for sample API requests.

## Phase 5 — Fees, invoices and payment ledger

Phase 5 adds fee invoicing and payment tracking:

- Admin/Staff can issue itemized invoices for active students, with issue/due dates, notes and EUR/USD/IRR currency support.
- Payment records support partial and full settlement, receipt/reference tracking and server-side overpayment prevention.
- Invoice state is shown as Issued, PartiallyPaid, Paid, Overdue or Cancelled. Invoices with confirmed payments cannot be cancelled.
- Parent and Student accounts can view only invoices belonging to their linked child / own student profile; the API enforces this scope.
- Financial summary totals are grouped by currency; different currencies are never summed together.
- Stimulsoft report key `fees` adds an invoice-level fees and payments report.

For an existing database, run `database/phase5-migration.sql` once after the Phase 3 and Phase 4 migrations. See `docs/finance-and-billing.md` for API details and important accounting/payment-gateway limitations.

## Phase 6 — School transportation

Phase 6 adds school transport operations: vehicle registry, route and ordered-stop setup, driver contact details, student-to-stop assignment with date-range and capacity checks, daily pickup/drop-off trip scheduling, trip status management, parent/student transport visibility, and a new Stimulsoft `transport` report.

Before upgrading an existing Phase 5 database, back it up and execute `database/phase6-migration.sql` once. See `docs/transportation.md` for the endpoints, roles, operational limitations, and setup details. GPS tracking, driver accounts, live maps and push notifications are not part of this phase.


## Phase 7 — Library & Inventory (v7.0.0)

This release adds the school library catalogue, student book loans and returns, inventory items, stock receipts/issues/adjustments, low-stock indicators, and Stimulsoft reports (`library`, `inventory`). The management workspace is available at `/admin/resources`.

For an existing Phase 6 database, back it up and execute `database/phase7-migration.sql` once. All resource-management endpoints require an Admin or Staff role. See `docs/library-and-inventory.md` for API details and current limitations.

## Phase 8 — Communications Center

Phase 8 adds an authenticated in-app communications center for notifications, direct messages, and bilingual role-targeted announcements. Admin and Staff can publish announcements; all authenticated roles can view announcements addressed to their role, receive notifications, and exchange direct messages. Read receipts and per-user access checks are included.

- Admin: `/admin/communications`
- Student / Parent / Teacher portal: `/portal/communications`
- API: `/api/communications/*`
- SQL Server upgrade: run `database/phase8-migration.sql` once after Phase 7, after taking a database backup.
- Full details: `docs/communications.md`.

Delivery in this phase is in-app only. SMTP/email, SMS providers, browser push, calendar events, and automatic notifications triggered by attendance, grades, or invoice due dates remain future integrations.


## Phase 9 — School Calendar (v9.0.0)

Adds a bilingual school calendar for academic dates, exams, parent meetings, holidays, events and teacher schedules. Published events create notifications through the Phase 8 notification center. Persian UI uses the Jalali calendar; English UI uses Gregorian dates.

- Admin: `/admin/calendar`
- Portal: `/portal/calendar`
- Stimulsoft report: `/admin/reports/calendar` and `/portal/reports/calendar`
- Migration: run `database/phase9-migration.sql` once on the Phase 8 database after backup.
- API: `GET/POST /api/calendar`, `PUT/DELETE /api/calendar/{id}` (role-restricted).

All event instants are stored in UTC and rendered in the browser's local timezone.


## Phase 10 — Human Resources & Payroll (v10.0.0)

Adds employee profiles linked to Staff/Teacher accounts, employment contracts, daily staff attendance, employee leave requests and approvals, monthly payroll generation, approval and payment tracking. Staff and teachers can use the self-service portal to submit leave requests and review their attendance and released payslips. Payroll and HR reports are generated through Stimulsoft Reports.

- Admin/HR workspace: `/admin/hr` (Admin and Staff)
- Employee self-service: `/portal/hr` (linked Staff and Teacher accounts)
- API: `/api/hr/*`
- Stimulsoft reports: `/admin/reports/hr-employees`, `/admin/reports/hr-attendance`, `/admin/reports/hr-leave`, `/admin/reports/payroll`
- Migration: back up the Phase 9 database, then run `database/phase10-migration.sql` once.
- Employee profile creation requires an existing active Staff or Teacher user account. Employee numbers and user links are unique.
- Payroll generation creates one draft per year/month and one slip per active employee. The administrator must approve the payroll before marking individual slips paid. Duplicate payroll periods and duplicate attendance days are prevented by unique indexes.
- Salary amounts are stored as decimal values with a currency code. Period totals are intentionally not combined across different currencies. Allowances and deductions in this release are default per-employee generation inputs; per-employee variable components, tax/social-insurance rules, bank transfer integration and country-specific payroll compliance remain future extensions.
- Attendance timestamps are UTC; dates are date-only. UI language follows the Persian/English application setting.

## Phase 11 — Business Intelligence & Analytics

The management analytics workspace is available at `/admin/analytics` for Admin and Staff accounts. It provides KPI summaries, normalized course performance, attendance trends, finance totals grouped by currency, student records flagged for human review, teacher workload indicators, and explainable rules-based operational insights.

Analytics API: `/api/analytics/overview`, `/academic`, `/attendance`, `/teachers`, and `/assistant/insights`. The assistant is deterministic and rules-based; it is not a generative AI integration. Its thresholds are starter indicators and must be reviewed by school leadership.

Stimulsoft report keys: `analytics-academic`, `analytics-attendance`, `analytics-finance`, `analytics-staff`. No new database tables are required. Optional query indexes are provided in `database/phase11-migration.sql`.

See `docs/analytics-and-intelligence.md` for calculations, limitations, security, and setup details.


## Phase 12 — AI Assistant

Phase 12 adds a server-configured OpenAI-compatible assistant with role-scoped context, bilingual UI, a metadata-only usage audit, and explicit human-review safeguards. See `docs/ai-assistant.md` and run `database/phase12-migration.sql`. Configure `DANESH_AI_API_KEY`, `Ai__BaseUrl`, and `Ai__Model` on the API server only; never expose provider keys to the browser. Admin/Staff use `/admin/ai-assistant`; portal users use `/portal/assistant`.

## Phase 13 — Mobile Application

Phase 13 adds a dedicated Expo / React Native mobile client in `mobile/`, secure token storage and refresh, role-aware learning views, calendar, communications, AI chat, and Expo push notifications. The backend now registers device tokens in `MobileDevices` and sends push messages for direct messages, published announcements, calendar events, and Admin/Staff broadcasts.

See `docs/mobile-app.md` for setup, EAS configuration, API URL configuration, migration, push notification behavior, and security notes. Run `database/phase13-migration.sql` once after backing up the existing database.


## Phase 14 — Production Security & Operations

Phase 14 adds TOTP multi-factor authentication, audit trail, login throttling, security headers, liveness/readiness health checks, Docker production baseline, GitHub Actions CI and SQL Server backup/restore scripts. See `docs/production-security-operations.md`.

Apply `database/phase14-migration.sql` after backing up the Phase 13 database. Configure production secrets using `.env.production.example`; never use the development placeholders in production.


### Phase 14 local startup note

Use `scripts/start-dev.ps1` on Windows or `scripts/start-dev.sh` on macOS/Linux. The scripts prompt for strong local SQL Server and initial administrator passwords and set the connection string for the API process. For production deployment, follow `docs/production-security-operations.md` and use `docker-compose.production.yml` with a completed `.env.production` file.

## Phase 15 — Multi-tenant SaaS

Danesh School now includes a shared-database multi-tenant foundation: tenant-aware authentication, EF Core global tenant filters, write-time tenant ownership enforcement, platform tenant provisioning, campus metadata, academic years/terms, organization units, and tenant-specific language/time-zone/currency settings. Existing Phase 14 data remains assigned to the `danesh-school` workspace.

- Upgrade an existing Phase 14 database with `database/phase15-migration.sql` after taking a backup.
- Configure `SeedPlatformAdmin__Email` and `SeedPlatformAdmin__Password` in the API secret store. Production requires a unique 16+ character platform administrator password.
- Sign in with the workspace slug as well as email/password. The original workspace slug is `danesh-school`.
- See `docs/phase15-multi-tenant.md` and `docs/phase15-smoke-tests.http` for API details and validation steps.

Phase 15 provides tenant-level isolation; campus-level operational partitioning, full granular module permissions, subscription billing and tenant lifecycle/retention automation remain follow-on work and are not represented as complete in this release.


## Phase 16 — Advanced RBAC

Phase 16 adds tenant-scoped custom roles, a module/action permission catalog, role-permission matrices, branch-scoped and expiring user role assignments, API authorization filters, and a bilingual administration screen at `/admin/access-control`. See `docs/phase16-rbac.md` and `docs/phase16-smoke-tests.http`. Apply `database/phase16-migration.sql` once to an existing Phase 15 database after taking a backup.


## Phase 17 — SaaS Subscription & Commercial Billing

Phase 17 adds subscription plans (Free, Basic, Professional, Enterprise), tenant-scoped subscriptions and invoices, a payment ledger, plan usage visibility, platform billing overview, and manual payment reconciliation. See `docs/phase17-saas-billing.md` and `docs/phase17-release-manifest.md`. Existing Phase 16 databases must run `database/phase17-migration.sql` once after backup.

**Payment boundary:** this phase does not process online payments. Platform operators manually reconcile payments until a payment provider is selected and integrated. Usage limits are exposed for visibility but are not yet centrally enforced across every write endpoint.

## Phase 18 — Stripe payment gateway

Phase 18 adds Stripe-hosted recurring Checkout, signed webhook verification, webhook idempotency, subscription payment activation, renewal-period synchronization, payment-failure state handling and provider-backed cancellation scheduling. Configure `Stripe__SecretKey`, `Stripe__WebhookSecret`, `Stripe__SuccessUrl` and `Stripe__CancelUrl` through a secret manager; see `docs/phase18-payment-gateway.md`. Existing Phase 17 databases must run `database/phase18-migration.sql` after backup. Stripe Automatic Tax requires account-level tax configuration and jurisdiction-specific review.

## Phase 19 — Enterprise Billing & Revenue Operations

Phase 19 adds a PlatformAdmin finance center at `/admin/platform-finance`, currency-separated MRR/ARR and operational churn indicators, invoice register, refund request/reconciliation workflow, dispute register, and a Stimulsoft invoice-register viewer endpoint. API-level subscription capacity enforcement now protects the core create operations for students (`POST /api/students`), users (`POST /api/users`) and branches (`POST /api/tenant/branches`). See `docs/phase19-enterprise-billing.md` and `docs/phase19-smoke-tests.http`.

For an existing Phase 18 database, take a SQL Server backup and apply `database/phase19-migration.sql` once. The migration creates refund and dispute tracking tables. Refund completion is an auditable record after the processor has executed the refund; this release does not itself execute Stripe refunds or automatically synchronize dispute webhooks. VAT/e-invoicing compliance remains jurisdiction-dependent and requires legal/accounting validation. MRR/ARR are grouped by currency and must not be summed across currencies.

## Phase 20 — AI-Powered Learning Intelligence

Phase 20 adds an explainable rules-based learning screening endpoint and a bilingual dashboard at `/admin/learning-intelligence`. It combines normalized recorded grades with 60-day attendance patterns, returns evidence and missing-data indicators, and shows class capacity plus descriptive monthly enrollment trends. A `learning-intelligence` report is available through the existing Stimulsoft React Viewer. The screening is a decision-support aid, not a validated predictive model or diagnosis; it must not drive automated grading, discipline, admission, or exclusion. No new database migration is required. See `docs/phase20-learning-intelligence.md` and `docs/phase20-smoke-tests.http`.



## Phase 21 — Personalized Learning & AI Tutor

Phase 21 activates the tenant-scoped learning workspace and educator studio. Students and parents use `/portal/learning`; Admin, Staff and Teachers use `/admin/learning-studio` to manage school-approved learning materials and review student submissions. The API provides approved-material-grounded tutor chat, topic-specific practice exercise generation without answer keys, educator-generated learning plans, student submissions and teacher review. Student access is limited to the student's own profile; Parent access is limited to linked children; Teachers are limited to assigned-class students for plan generation and review. Apply `database/phase21-migration.sql` once to an existing Phase 20 SQL Server database after a verified backup. Fresh databases created from the current EF model already include the new tables and must not run the migration again. AI keys remain server-side. See `docs/phase21-ai-tutor.md`, `docs/phase21-release-manifest.md` and `docs/phase21-smoke-tests.http`.

The learning plan generator is rules-based, AI practice is not auto-graded, and official scores are reserved for teachers. Review AI provider data-processing terms and child/student privacy requirements before production use.
"# danesh-school-platform" 
