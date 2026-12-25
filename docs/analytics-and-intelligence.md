# Phase 11 — Business Intelligence & School Analytics

## Scope

Phase 11 adds read-only management analytics over existing academic, attendance, finance, and HR data. It does not create a second source of truth and introduces no new business tables.

## API

All endpoints require an authenticated `Admin` or `Staff` role:

- `GET /api/analytics/overview` — active student/teacher/class/employee KPIs, normalized grade average, current-month attendance counts, and financial totals grouped by currency.
- `GET /api/analytics/academic` — course performance normalized to each assessment maximum and a review queue for students whose recorded average is below 60%.
- `GET /api/analytics/attendance` — daily attendance totals and absence rates for the last 30 days.
- `GET /api/analytics/teachers` — teacher subject, assigned class count, and active enrollment count. These are workload indicators, not teaching-quality scores.
- `GET /api/analytics/assistant/insights` — deterministic threshold-based insights for academics, attendance, and overdue invoices.

## Explainability and limitations

The assistant endpoint is deliberately rules-based (`method: RulesBased`), not a generative AI model. Every insight includes evidence describing the source calculation. The grade review threshold is 60%; the attendance alert threshold is 10% absence records over the last 30 days. These are configurable starter thresholds, not validated educational standards. The review queue is a signal for human review, not a diagnosis or automatic intervention.

Financial amounts are grouped by currency and must never be summed across currencies. The current model does not provide a reliable teacher-to-course-to-grade attribution, so teacher analytics reports workload counts only and do not claim teacher effectiveness.

## Stimulsoft reports

The following report keys are available through the existing Stimulsoft React Viewer:

- `analytics-academic`
- `analytics-attendance`
- `analytics-finance`
- `analytics-staff`

## Frontend

Open `/admin/analytics`. The page is bilingual and follows the selected Persian RTL / English LTR direction. It consumes the analytics API and links to the Stimulsoft reports.

## Database

No schema migration is required. `database/phase11-migration.sql` adds optional indexes for the analytics query paths. Back up the database and run the script once after phase 10 if you want these indexes.

## Security

Analytics endpoints and analytics reports are restricted to `Admin` and `Staff`. No student-facing access is provided. Avoid exporting or sharing student risk lists outside authorized school workflows.

## Phase 20 — Learning Intelligence extension

The new `GET /api/analytics/learning-intelligence` endpoint and `/admin/learning-intelligence` page add a transparent screening queue based on recorded grades and attendance from the previous 60 days. Each row returns its evidence and a supportive next-step suggestion. It is not a validated predictive model. Missing data is explicitly surfaced and must not be interpreted as low risk. Do not use the score for automated grading, discipline, admission, or exclusion. A Stimulsoft `learning-intelligence` report is available through the existing report viewer. See `phase20-learning-intelligence.md` for the scoring rule and release checks.
