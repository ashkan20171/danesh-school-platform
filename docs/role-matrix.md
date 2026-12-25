# Role and data-access matrix

| Capability | Admin | Staff | Teacher | Student | Parent |
|---|---:|---:|---:|---:|---:|
| User account management | Full | — | — | — | — |
| All student records | Full | Read/write | Assigned classes only | Self | Linked children only |
| Create/edit student records | Yes | Yes | No | No | No |
| Assign classes / create teachers | Yes | Read | — | — | — |
| Attendance entry | Yes | Yes | Assigned classes only | Read self | Read linked children |
| Grade entry | Yes | Yes | Students enrolled in assigned classes | Read self | Read linked children |
| Reporting | All data | All data | Assigned-class students | Self | Linked children |
| Portal profile | Yes | Yes | Yes | Yes | Yes |

## Enforcement
- API controllers enforce role authorization.
- Student and parent data access is additionally filtered by profile links.
- Teacher scope is resolved through `Teacher.UserId` → `SchoolClass.TeacherId` → class enrollments.
- UI visibility is not an authorization boundary; the server remains authoritative.
- Student/teacher profile linking and parent-child linking are Admin-only.

## Phase 4 — examinations

| Capability | Admin | Staff | Teacher | Student | Parent |
|---|---:|---:|---:|---:|---:|
| List exams / options | Yes | Yes | Own classes | No | No |
| Create exam | Yes | Yes | Own classes | No | No |
| Add questions / publish | Yes | Yes | Own classes | No | No |
| View available exams / start / submit | No | No | No | Own active enrollments | No |
| View exam results | Yes | Yes | Own classes | Own attempts | Linked children through scoped result/report |
| Manually grade essay answers | Yes | Yes | Own classes | No | No |
| Stimulsoft exam-results report | Scoped by role | Scoped by role | Assigned students | Own records | Linked children |


## Phase 10 — HR and payroll

| Capability | Admin | Staff | Teacher | Student | Parent |
|---|---:|---:|---:|---:|---:|
| Employee directory / create profile | Full | Full | — | — | — |
| View own HR profile / attendance | Yes | Own | Own | — | — |
| Record staff attendance | Full | Full | — | — | — |
| Submit own leave request | — | Own | Own | — | — |
| Review leave requests | Full | Full | — | — | — |
| Generate / approve payroll | Full | — | — | — | — |
| Mark payslips paid | Full | — | — | — | — |
| View released own payslips | Yes | Own | Own | — | — |
| HR / payroll Stimulsoft reports | Full | Full | — | — | — |

The API enforces the employee-to-user link for self-service endpoints. Payroll generation and approval/payment operations are Admin-only. UI visibility is not an authorization boundary.


## Phase 15 — platform boundary

| Capability | PlatformAdmin | Tenant Admin | Staff / Teacher / Student / Parent |
|---|---:|---:|---:|
| List and provision school tenants | Full | — | — |
| Suspend / activate a tenant | Full | — | — |
| Create first tenant administrator | Full (during tenant creation) | — | — |
| Manage own tenant campuses, years, terms and units | — | Full | Read according to endpoint role |
| Read or modify another tenant's operational records | — | — | — |

Tenant boundaries are enforced by the signed tenant claim and EF Core global filters. Platform-wide tenant APIs are protected by the distinct `PlatformAdmin` role.
