# Phase 21 — Personalized Learning & AI Tutor

## Scope

Phase 21 activates and completes the learning workspace already represented in the domain model and API: a bilingual AI tutor grounded in approved school materials, student-specific practice exercises, personalized learning plans, and teacher review workflows. The web learner workspace is `/portal/learning`; the educator studio is `/admin/learning-studio`. Student/Parent mobile accounts also receive an AI Tutor tab.

## API

All routes require an authenticated JWT and retain tenant-scoped EF Core query filters.

- `GET /api/learning/workspace?studentId={id}` — authorized student's current plan and recent exercises.
- `GET /api/learning/knowledge` — approved material visible to educators, plus their own pending material.
- `POST /api/learning/knowledge` — add school learning material; Admin-created material is approved immediately, other educator submissions await approval.
- `POST /api/learning/knowledge/{id}/approve` — Admin approval.
- `POST /api/learning/tutor/chat` — tutor conversation grounded in approved learning documents and limited student grade evidence.
- `POST /api/learning/plans/generate` — educator-generated plan based on the student's recent recorded grades.
- `POST /api/learning/exercises/generate` — generate and persist five practice questions without answer keys; supports optional `Topic` and `CourseId`.
- `POST /api/learning/exercises/{id}/submit` — Student-only submission for teacher review.
- `GET /api/learning/teacher/review-queue` — authorized teacher/staff review queue.
- `POST /api/learning/submissions/{id}/review` — educator feedback and official teacher score.

AI chat and exercise generation reuse the server-side `Ai:ApiKey` / `DANESH_AI_API_KEY`, `Ai:BaseUrl`, `Ai:Model`, `SchoolAi` HTTP client, and the `ai-chat` rate-limit policy. No provider secret is sent to web or mobile clients.

## Access control and privacy

- Student accounts resolve only their own linked student record.
- Parent accounts resolve only children linked through `StudentGuardians`; parents can view progress and request practice but cannot submit student work.
- Teachers are restricted to students in their assigned classes for plan creation and submission review.
- Educator content and student records remain tenant-scoped.
- Only approved knowledge documents are included in tutor context; unapproved content is not used for student answers.
- AI context includes grade-level information, approved material, and limited grade evidence. Avoid uploading sensitive or unnecessary personal data in learning documents.
- AI chat logs metadata/lengths rather than full conversation content.
- AI practice does not expose answer keys. Official scores and feedback are assigned by educators, not generated automatically by the tutor.

## Database migration

For an existing Phase 20 SQL Server database, take a verified backup and apply `database/phase21-migration.sql` exactly once. It creates `LearningKnowledgeDocuments`, `PersonalizedLearningPlans`, `LearningExercises`, and `LearningSubmissions`, and seeds `learning.manage` and `learning.review` permissions when the permission catalog exists. Fresh databases created from the current EF model already include these tables; do not re-run the migration.

## Limitations

- Retrieval is a bounded selection of approved school learning documents, not a full vector-database semantic search implementation.
- The current learning plan generator is rules-based on recorded grade averages, not a validated predictive model.
- AI-generated practice has no answer key and is not auto-graded. A teacher must review submissions and set official scores.
- Parent accounts cannot submit on behalf of a student; the student must sign in.
- Provider suitability, data processing, retention, parental notices/consent, and local child/student privacy requirements must be reviewed before enabling the AI features for minors.

## Verification

Run .NET 10 backend build and SQL-backed integration tests, `npm run build` in `frontend`, and Expo validation/build in `mobile`. Use `phase21-smoke-tests.http`, including negative tests for cross-student and cross-tenant access.
