# Human Resources & Payroll — Phase 10

## Data model
- `EmployeeProfile`: one active Staff/Teacher account, unique employee number, department, position, hire date, contract type, base salary and ISO currency code.
- `EmploymentContract`: versioned contract number, effective dates, contract type, salary, currency and status.
- `StaffAttendance`: one record per employee and calendar date; timestamps are stored in UTC.
- `EmployeeLeaveRequest`: employee-submitted leave with date range, requested days, reason, review decision and reviewer audit fields.
- `PayrollPeriod`: unique year/month and workflow status (`Draft`, `Approved`, `Paid`).
- `PayrollSlip`: one employee statement per payroll period with base salary, allowances, deductions, gross and net pay, currency and payment audit fields.

## Workflow
1. An Admin/Staff user creates an employee profile linked to an existing active `Staff` or `Teacher` account.
2. HR users record employee contracts and daily attendance.
3. An employee submits a leave request through `/portal/hr`; HR approves or rejects it.
4. An Admin generates a monthly draft. The current release applies the entered default allowance and deduction to each active employee, and stores each employee's currency independently.
5. An Admin approves the draft. Only then can individual payslips be marked paid.
6. Employees can view their own attendance, leave requests and non-draft payslips in the self-service portal.

## API
- `GET/POST /api/hr/employees`
- `GET /api/hr/me`
- `GET/POST /api/hr/employees/{id}/contracts`
- `GET/POST /api/hr/attendance`
- `GET/POST /api/hr/leave`
- `PATCH /api/hr/leave/{id}/decision`
- `GET /api/hr/payroll/periods`
- `POST /api/hr/payroll/generate`
- `GET /api/hr/payroll/periods/{id}/slips`
- `POST /api/hr/payroll/periods/{id}/approve`
- `POST /api/hr/payroll/slips/{id}/pay`
- `GET /api/hr/my-payslips`

## Security
- Admin and Staff can administer employee profiles, contracts, attendance and leave review.
- Only Admin can generate, approve and mark payroll paid.
- Self-service requests are scoped to the employee profile linked to the authenticated user ID.
- Unique indexes prevent duplicate employee numbers, account links, attendance dates, payroll periods and employee slips per period.
- The UI is not an authorization boundary; API role and ownership checks are authoritative.

## Current scope and exclusions
This is an operational starter payroll workflow, not a country-certified payroll engine. It does not calculate tax, pension/social-insurance, overtime, unpaid-day proration, collective-agreement rules or statutory deductions. Default allowance/deduction values are applied uniformly during generation; per-employee variable components and payroll corrections are future enhancements. Payment marking is an internal record only; no bank or payment provider is connected. Legal payroll rules must be configured and reviewed for the school's jurisdiction before production use.

## Migration
Back up the Phase 9 database, then execute `database/phase10-migration.sql` once. The script creates the six Phase 10 tables and their constraints/indexes.
