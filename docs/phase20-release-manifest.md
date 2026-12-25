# Phase 20 Release Manifest

- Explainable rules-based student learning screening endpoint.
- Evidence and missing-data indicators returned per student.
- Class capacity and descriptive monthly enrollment trend.
- Bilingual learning intelligence dashboard at `/admin/learning-intelligence`.
- Stimulsoft report key `learning-intelligence` added to the existing report viewer.
- No new database entities; no migration required.
- Existing tenant query filters and permission gates are reused.

## Required release checks
1. Run `dotnet restore` and `dotnet build DaneshSchool.sln` with .NET 10 SDK.
2. Run the API against a non-production SQL Server database and verify the current tenant sees only its own records.
3. Verify `analytics.view` and `reports.view` permissions for intended Admin/Staff roles.
4. Verify empty grades/attendance render as insufficient data, not a zero-risk conclusion.
5. Verify the Stimulsoft viewer can initialize and render `learning-intelligence`.
6. Run frontend install/build and test both Persian RTL and English LTR.
7. Review all screening results with qualified staff before any intervention.
