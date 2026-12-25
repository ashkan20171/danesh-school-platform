param([Parameter(Mandatory=$true)][string]$BackupFile, [string]$Container = "danesh-school-sql", [string]$Database = "DaneshSchoolDb")
$ErrorActionPreference = "Stop"
if (-not $env:MSSQL_SA_PASSWORD) { throw "Set MSSQL_SA_PASSWORD in the environment first." }
if (-not (Test-Path $BackupFile)) { throw "Backup file not found: $BackupFile" }
Write-Warning "RESTORE will replace the target database. Verify the backup and stop application traffic first."
$confirm = Read-Host "Type RESTORE $Database to continue"
if ($confirm -ne "RESTORE $Database") { throw "Restore cancelled." }
$containerFile = "/var/opt/mssql/backup/restore-target.bak"
docker exec $Container /bin/bash -c "mkdir -p /var/opt/mssql/backup"
docker cp (Resolve-Path $BackupFile).Path "${Container}:$containerFile"
if ($LASTEXITCODE -ne 0) { throw "Could not copy backup to SQL Server container." }
$sql = "RESTORE VERIFYONLY FROM DISK = N'$containerFile' WITH CHECKSUM; ALTER DATABASE [$Database] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; RESTORE DATABASE [$Database] FROM DISK = N'$containerFile' WITH REPLACE; ALTER DATABASE [$Database] SET MULTI_USER;"
docker exec $Container /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P $env:MSSQL_SA_PASSWORD -C -Q $sql
if ($LASTEXITCODE -ne 0) { throw "Database restore failed. Inspect SQL Server logs before restarting the app." }
Write-Host "Restore completed. Verify application data before reopening traffic." -ForegroundColor Green
