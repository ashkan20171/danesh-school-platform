# Phase 20 — AI-Powered Learning Intelligence

## Scope
This phase adds an explainable, rules-based learning screening endpoint and a bilingual administrator/staff dashboard. It is intentionally not presented as a trained or validated machine-learning model.

## API
- `GET /api/analytics/learning-intelligence`
  - Requires authentication and the existing `analytics.view` permission.
  - Uses the current tenant-scoped `SchoolDbContext` query filters.
  - Reviews up to 1,000 active students.
  - Uses normalized recorded grades and attendance records from the last 60 days.
  - Returns risk score, level, evidence, recommended supportive follow-up, class capacity, and monthly enrollment counts.
- `POST /api/reports/learning-intelligence/InitViewer`
- `POST /api/reports/learning-intelligence/GetReport`
  - Uses the existing Stimulsoft React Viewer and the existing report permission/session flow.

## Screening rule (ExplainableRulesV1)
- Academic component: up to 60 points, increasing as recorded average falls below 70%.
- Attendance component: up to 40 points, increasing when the 60-day absence rate exceeds 5%.
- Levels: Low 0–29, Moderate 30–59, High 60–100.
- No grade records or no recent attendance are explicitly reported as missing evidence. Missing data must not be interpreted as positive performance.

## Safeguards
- This is a screening aid, not a diagnosis, validated prediction, or automated decision system.
- Do not use the score for automated grading, discipline, admission, exclusion, or other high-impact decisions.
- Staff must verify source records and consider context with the student/family before acting.
- The endpoint does not expose birth dates, guardian contacts, or other unnecessary student profile data.
- No new tables or database migration are required in this phase.

## UI
- Route: `/admin/learning-intelligence`
- Persian/English labels and RTL/LTR support.
- Filters by screening level and student search.
- Class capacity and monthly enrollment trends are descriptive indicators, not enrollment forecasts.

## Validation
Static source checks are documented in `phase20-release-manifest.md`. A full .NET build, SQL Server integration run, and browser build must be completed in an environment with the .NET 10 SDK, SQL Server, and installed npm dependencies.
