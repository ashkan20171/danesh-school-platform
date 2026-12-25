param([string]$Container = "danesh-school-sql", [string]$Database = "DaneshSchoolDb", [string]$OutputDirectory = ".\backups")
$ErrorActionPreference = "Stop"
if (-not $env:MSSQL_SA_PASSWORD) { throw "Set MSSQL_SA_PASSWORD in the environment first." }
New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
$stamp = Get-Date -Format "yyyyMMdd-HHmmss"
$containerFile = "/var/opt/mssql/backup/${Database}-${stamp}.bak"
docker exec $Container /bin/bash -c "mkdir -p /var/opt/mssql/backup"
if ($LASTEXITCODE -ne 0) { throw "Could not create SQL Server backup directory." }
$sql = "BACKUP DATABASE [$Database] TO DISK = N'$containerFile' WITH INIT, COMPRESSION, CHECKSUM; RESTORE VERIFYONLY FROM DISK = N'$containerFile' WITH CHECKSUM;"
docker exec $Container /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P $env:MSSQL_SA_PASSWORD -C -Q $sql
if ($LASTEXITCODE -ne 0) { throw "SQL Server backup/verification failed." }
$localFile = Join-Path $OutputDirectory "${Database}-${stamp}.bak"
docker cp "${Container}:$containerFile" $localFile
if ($LASTEXITCODE -ne 0) { throw "Could not copy backup out of container." }
Write-Host "Verified backup: $localFile" -ForegroundColor Green
