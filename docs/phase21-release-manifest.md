# Danesh School Phase 21 Release Manifest

- Feature: Personalized Learning & AI Tutor
- Backend: `backend/DaneshSchool.API/Controllers/LearningTutorController.cs`
- Domain: `LearningKnowledgeDocument`, `PersonalizedLearningPlan`, `LearningExercise`, `LearningSubmission`
- Web learner workspace: `/portal/learning`
- Web educator studio: `/admin/learning-studio`
- Mobile: Student/Parent `AI tutor` tab in `mobile/App.js`
- Database migration: `database/phase21-migration.sql`
- AI provider: Reuses server-side `Ai:ApiKey` / `DANESH_AI_API_KEY`, `Ai:BaseUrl`, `Ai:Model`
- Reporting: Existing Stimulsoft reporting remains unchanged; no new Stimulsoft report is introduced in this phase

## Release gates

1. Back up the Phase 20 SQL Server database and apply `database/phase21-migration.sql` once; do not apply it to a fresh DB already created from the current EF model.
2. Verify Student accounts can access only their own workspace and exercises.
3. Verify Parent accounts can access only linked children and cannot submit work as the student.
4. Verify Teacher plan creation and review are limited to assigned-class students.
5. Verify pending knowledge material is not used by the tutor before Admin approval.
6. Verify chat and exercise generation are rate-limited and provider errors do not expose secrets.
7. Verify no answer key is exposed in generated practice questions.
8. Review AI provider data-processing terms and child/student privacy requirements before production use.
9. Run .NET 10 backend build/integration tests, frontend production build, Expo validation and cross-tenant authorization tests.
