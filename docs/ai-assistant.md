# Phase 12 — AI Assistant

## Capabilities
- OpenAI-compatible Chat Completions provider configured only on the API server.
- Role-scoped context: aggregate school metrics for Admin/Staff, assigned classes for Teachers, linked children for Parents, and own profile for Students.
- No arbitrary SQL, tool execution, write actions, or autonomous student decisions.
- Usage audit stores metadata only (role, model, lengths, status); prompts and answers are not persisted.
- AI output is advisory and must be reviewed by responsible staff.
- Per-user rate limit: 10 chat requests per minute.
- Stimulsoft report key: `ai-usage` (Admin/Staff only); it contains usage metadata, not prompts or answers.

## Configuration
Set these server environment variables (never put API keys in Vite/frontend env files):

```powershell
$env:DANESH_AI_API_KEY = "your-provider-key"
$env:Ai__BaseUrl = "https://api.openai.com/v1"
$env:Ai__Model = "gpt-4.1-mini"
dotnet run --project backend\DaneshSchool.API\DaneshSchool.API.csproj
```

Linux/macOS: `export DANESH_AI_API_KEY="your-provider-key"` before starting the API.

For OpenAI-compatible providers, `Ai:BaseUrl` must be the API root ending before `/chat/completions`. `Ai:Model` must be supported by the selected provider. The API key is read from `Ai:ApiKey` or `DANESH_AI_API_KEY`.

## Database
Run `database/phase12-migration.sql` once against the existing Phase 11 database. It creates `AiInteractions` for metadata-only usage auditing.

## Routes
- `GET /api/ai/status` — reports whether the server key is configured (never returns the key).
- `POST /api/ai/chat` — role-scoped assistant response (10 requests/minute/user).
- Stimulsoft: `/admin/reports/ai-usage`.
- Admin: `/admin/ai-assistant`; portal: `/portal/assistant`.

## Privacy and safety
- Provider requests contain only the signed-in user's authorized context and the conversation's last eight user turns (client-supplied assistant messages are ignored).
- Do not send secrets, full student identifiers, or unrelated records to the model.
- Review provider data retention and processing terms before production use, especially for minors' data.
- Use TLS, redact authorization headers, rotate API keys, and restrict provider egress.
- The assistant cannot change grades, attendance, invoices, payroll, user access, or school records.
- Apply local data-protection requirements and obtain the necessary school/guardian approvals before enabling an external provider.
