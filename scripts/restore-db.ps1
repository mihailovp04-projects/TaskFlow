param(
    [Parameter(Mandatory = $true)]
    [string]$BackupPath
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
$BackupPath = (Resolve-Path $BackupPath).Path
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
$containerFile = "$containerDir/restore.bak"

Write-Host "Copying $BackupPath into the container..."
docker compose exec -T sqlserver mkdir -p $containerDir
if ($LASTEXITCODE -ne 0) { throw "Could not create $containerDir. Is the stack running? (docker compose ps)" }

docker cp $BackupPath "${container}:$containerFile"
if ($LASTEXITCODE -ne 0) { throw "docker cp failed" }

Write-Host "Stopping API to release database connections..."
docker compose stop api

try {
    Write-Host "Running RESTORE DATABASE..."
    docker compose exec -T -e SQLCMDPASSWORD=$password sqlserver /opt/mssql-tools18/bin/sqlcmd `
        -S localhost -U sa -C -b `
        -Q "IF DB_ID('TaskFlowDb') IS NOT NULL ALTER DATABASE TaskFlowDb SET SINGLE_USER WITH ROLLBACK IMMEDIATE; RESTORE DATABASE TaskFlowDb FROM DISK = N'$containerFile' WITH REPLACE; ALTER DATABASE TaskFlowDb SET MULTI_USER;"
    if ($LASTEXITCODE -ne 0) { throw "RESTORE DATABASE failed" }
}
finally {
    Write-Host "Starting API..."
    docker compose start api
}

Write-Host "Database restored from $BackupPath"