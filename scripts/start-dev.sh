#!/usr/bin/env bash
set -euo pipefail
read -rsp "Enter a strong SQL Server SA password: " MSSQL_SA_PASSWORD; echo
read -rsp "Enter initial admin password (12+ characters): " SeedAdmin__Password; echo
if [ "${#SeedAdmin__Password}" -lt 12 ]; then echo "Initial admin password must be at least 12 characters." >&2; exit 1; fi
SeedPlatformAdmin__Email="${SeedPlatformAdmin__Email:-platform-admin@danesh.local}"
read -rsp "Enter platform admin password (16+ characters): " SeedPlatformAdmin__Password; echo
if [ "${#SeedPlatformAdmin__Password}" -lt 16 ]; then echo "Platform admin password must be at least 16 characters." >&2; exit 1; fi
export MSSQL_SA_PASSWORD SeedAdmin__Password SeedPlatformAdmin__Email SeedPlatformAdmin__Password
export ConnectionStrings__SchoolDb="Server=localhost,1433;Database=DaneshSchoolDb;User Id=sa;Password=${MSSQL_SA_PASSWORD};TrustServerCertificate=True;Encrypt=True"
docker compose up -d sqlserver
npm run dev --prefix frontend &
dotnet run --project backend/DaneshSchool.API/DaneshSchool.API.csproj --launch-profile DaneshSchool.API
