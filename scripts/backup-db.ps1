$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

$envFile = Join-Path $root ".env"
if (-not (Test-Path $envFile)) {
    throw "File .env not found in $root. Create it: Copy-Item .env.example .env"
}

$password = ((Get-Content $envFile | Select-String '^MSSQL_SA_PASSWORD=').Line -split '=', 2)[1]
if ([string]::IsNullOrWhiteSpace($password)) {
    throw "MSSQL_SA_PASSWORD is not set in .env"
}

$container = "taskflow-sql"
$containerDir = "/var/opt/mssql/backup"
$containerFile = "$containerDir/TaskFlowDb.bak"

Write-Host "Creating backup folder in the container..."
docker compose exec -T sqlserver mkdir -p $containerDir
if ($LASTEXITCODE -ne 0) { throw "Could not create $containerDir. Is the stack running? (docker compose ps)" }

Write-Host "Running BACKUP DATABASE..."
docker compose exec -T -e SQLCMDPASSWORD=$password sqlserver /opt/mssql-tools18/bin/sqlcmd `
    -S localhost -U sa -C -b `
    -Q "BACKUP DATABASE TaskFlowDb TO DISK = N'$containerFile' WITH INIT, FORMAT"
if ($LASTEXITCODE -ne 0) { throw "BACKUP DATABASE failed" }

$backupDir = Join-Path $root "backups"
New-Item -ItemType Directory -Force -Path $backupDir | Out-Null

$stamp = Get-Date -Format "yyyyMMdd-HHmm"
$target = Join-Path $backupDir "TaskFlowDb-$stamp.bak"

Write-Host "Copying backup to the host..."
docker cp "${container}:$containerFile" $target
if ($LASTEXITCODE -ne 0) { throw "docker cp failed" }

Write-Host "Backup saved: $target"