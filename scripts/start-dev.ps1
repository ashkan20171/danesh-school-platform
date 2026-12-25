$ErrorActionPreference = "Stop"
if (-not $env:MSSQL_SA_PASSWORD) { $env:MSSQL_SA_PASSWORD = Read-Host "Enter a strong SQL Server SA password" }
if (-not $env:SeedAdmin__Password) { $env:SeedAdmin__Password = Read-Host "Enter initial admin password (12+ characters)" }
if ($env:SeedAdmin__Password.Length -lt 12) { throw "Initial admin password must be at least 12 characters." }
if (-not $env:SeedPlatformAdmin__Email) { $env:SeedPlatformAdmin__Email = "platform-admin@danesh.local" }
if (-not $env:SeedPlatformAdmin__Password) { $env:SeedPlatformAdmin__Password = Read-Host "Enter platform admin password (16+ characters)" }
if ($env:SeedPlatformAdmin__Password.Length -lt 16) { throw "Platform admin password must be at least 16 characters." }
$env:ConnectionStrings__SchoolDb = "Server=localhost,1433;Database=DaneshSchoolDb;User Id=sa;Password=$($env:MSSQL_SA_PASSWORD);TrustServerCertificate=True;Encrypt=True"
Write-Host "Starting SQL Server container..." -ForegroundColor Cyan
docker compose up -d sqlserver
Write-Host "Waiting for SQL Server to become ready..." -ForegroundColor Yellow
$ready = $false
for ($i = 0; $i -lt 40; $i++) {
    docker exec danesh-school-sql /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P $env:MSSQL_SA_PASSWORD -C -Q "SELECT 1" *> $null
    if ($LASTEXITCODE -eq 0) { $ready = $true; break }
    Start-Sleep -Seconds 3
}
if (-not $ready) { throw "SQL Server did not become ready. Check: docker compose logs sqlserver" }
Write-Host "Starting ASP.NET Core API in a new PowerShell window..." -ForegroundColor Green
Start-Process powershell -ArgumentList "-NoExit", "-Command", "Set-Location '$PSScriptRoot\..\backend\DaneshSchool.API'; dotnet run --launch-profile DaneshSchool.API"
Write-Host "Starting React frontend in a new PowerShell window..." -ForegroundColor Green
Start-Process powershell -ArgumentList "-NoExit", "-Command", "Set-Location '$PSScriptRoot\..\frontend'; npm install; npm run dev"
Write-Host "Frontend: http://localhost:5173 | Admin: http://localhost:5173/admin | API: https://localhost:7001/swagger"
