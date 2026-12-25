# Online examinations — Phase 4

## Lifecycle

1. An Admin or a Teacher creates a Draft exam and selects a course, class, availability window, duration, attempt limit and total score.
2. Questions are added while the exam is Draft. Supported question types are `SingleChoice` (one correct option) and `Essay`.
3. Publishing validates that at least one question exists, each single-choice question has exactly one correct option, and the sum of question scores does not exceed the exam maximum.
4. A student with an active enrollment in the selected class can start the exam during its availability window, subject to the attempt limit.
5. The API returns question text and options without exposing correct-answer flags.
6. Single-choice answers are auto-graded on submission. Essay answers remain pending until the assigned teacher or an Admin grades them.
7. Students and linked parents can view scoped results; teachers can view results only for their assigned classes.

## Security and integrity

- Authorization is enforced on the API, not only in the React interface.
- Teacher class scope is checked when creating, publishing, listing, and grading exams.
- Student enrollment is checked at attempt creation.
- The API validates selected options against the question, attempt ownership, duplicate question answers, duration and exam closing time.
- Correct option flags are omitted from student attempt payloads.
- Do not expose answer keys in client-side source or logs.

## Operational notes

- All exam timestamps are stored as UTC. The browser converts `datetime-local` values to ISO timestamps before submission.
- Existing databases need `database/phase4-migration.sql` applied once.
- Stimulsoft `exam-results` is an additional report key and uses the existing report-session mechanism.
- For production, use HTTPS, a managed secret store for JWT and Stimulsoft keys, SQL backups, and distributed cache for report sessions in multi-instance deployments.
