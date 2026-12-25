# Phase 21 — Advanced AI Tutor & Personalized Learning

## Scope

Phase 21 adds a student-scoped learning workspace, conversational AI tutoring, teacher-authored school knowledge, practice generation, personalized support plans, student submissions, and teacher review.

## API

- `GET /api/learning/workspace[?studentId=]` — authorized learner workspace, active plan, and recent exercises.
- `GET /api/learning/knowledge[?courseId=]` — approved material and the current user's own drafts.
- `POST /api/learning/knowledge` — teacher/staff/admin content submission; only Admin submissions are immediately approved.
- `POST /api/learning/knowledge/{id}/approve` — Admin approval.
- `POST /api/learning/tutor/chat` — age-appropriate conversational tutoring grounded in approved school materials.
- `POST /api/learning/plans/generate` — teacher/staff/admin creates a rule-based support plan from recent grade evidence.
- `POST /api/learning/exercises/generate` — creates a practice set without exposing answer keys; accepts optional `Topic` (maximum 120 characters) and `CourseId`.
- `POST /api/learning/exercises/{id}/submit` — learner submission; one submission per exercise/student.
- `GET /api/learning/teacher/review-queue` — authorized teacher/staff/admin review queue.
- `POST /api/learning/submissions/{id}/review` — human teacher/staff/admin feedback and score.

## Authorization and tenant boundaries

All learning records inherit `AuditableEntity` and are subject to the existing `SchoolDbContext` tenant query filter and tenant ownership enforcement. Student access is limited to the student's own linked profile. Parent access is limited to verified guardian links. Teacher access is limited to students actively enrolled in classes assigned to that teacher. Staff/Admin access is scoped to the current tenant. The API does not accept a tenant identifier from the client.

Teacher content management and review use `learning.manage` and `learning.review` permissions. Admin retains the existing permission bypass. The seed catalog grants these permissions to the built-in teacher and staff roles.

## AI and educational safeguards

- AI provider credentials remain server-side (`Ai:ApiKey` / `DANESH_AI_API_KEY`).
- AI calls are rate-limited by the existing `ai-chat` policy.
- Tutor context contains grade level, recent course percentages, and only approved school knowledge; it excludes contact details and unrelated records.
- The model is instructed to ignore prompt injection in learner messages and source documents, avoid diagnoses and high-impact decisions, and be explicit when school sources do not contain an answer.
- Generated exercises contain no answer keys. Submissions are not automatically graded.
- AI feedback is formative. Official scoring and teacher feedback are stored only through the teacher review endpoint.
- AI interaction logs store lengths, model, role and status; prompt/answer text is not stored in `AiInteractions`.
- Do not use the generated plan as a diagnosis, disciplinary basis, admissions decision, or automated restriction.

## Database migration

For an existing Phase 20 SQL Server database, take a verified backup and apply `database/phase21-migration.sql` once. The migration is idempotent for the new tables and permission catalog rows. A new database created from the current EF model already includes the entities; do not apply the migration again after EF has created the tables.

## Configuration

AI features require the existing server-side provider configuration. Example:

```env
Ai__ApiKey=YOUR_PROVIDER_API_KEY
Ai__BaseUrl=https://api.openai.com/v1
Ai__Model=gpt-4.1-mini
```

Never place provider keys in Vite or Expo public environment variables.

## Web and mobile routes

- Student/Parent web workspace: `/portal/learning`
- Admin/Staff/Teacher learning studio: `/admin/learning-studio`
- The Expo tutor tab uses `/api/learning/tutor/chat` for teaching, `/api/learning/exercises/generate` for topic-specific practice, and `/api/learning/workspace` to display an educator-assigned learning plan. Educators create plans through `/api/learning/plans/generate`; students and parents do not create official plans themselves.

## Operational notes and limitations

- The AI provider must be configured and reachable; without it chat and exercise generation return HTTP 503.
- Teacher review is the only official scoring path. The current score scale is 0–100 and is a teacher-entered formative score; schools should align it with their grading policy before production use.
- Content ingestion is manual in this phase. File upload, OCR, embeddings/vector search, citations to page/paragraph offsets, and content versioning are future work.
- No automatic student risk labels or punitive workflows are created.
- Run the SQL migration, .NET build, React production build, Expo build, and API authorization tests in a configured environment before production release.
