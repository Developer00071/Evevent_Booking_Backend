# Builds TripTix on this computer and starts it in Docker using only local images
# (postgres, redis, mailpit and mcr.microsoft.com/dotnet/aspnet:10.0). Nothing is downloaded from Docker Hub.
#   scripts\docker-local.cmd          (or: powershell -ExecutionPolicy Bypass -File scripts\docker-local.ps1)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root
$env:Path = [Environment]::GetEnvironmentVariable('Path', 'Machine') + ';' + [Environment]::GetEnvironmentVariable('Path', 'User')

function Step($text) { Write-Host "`n==> $text" -ForegroundColor Cyan }

if (-not (Test-Path .env)) { throw '.env not found. Copy .env.example to .env and set POSTGRES_PASSWORD and JWT_KEY.' }

$images = @('postgres:17-alpine', 'redis:7-alpine', 'axllent/mailpit:latest', 'mcr.microsoft.com/dotnet/aspnet:10.0')
$missing = @($images | Where-Object { -not (docker image ls -q $_) })
if ($missing.Count -gt 0) { throw "Not downloaded yet: $($missing -join ', '). Run 'docker pull <image>' when the network allows." }

Step 'Building the React app'
Push-Location frontend
if (-not (Test-Path node_modules)) { npm.cmd ci --no-audit --no-fund; if ($LASTEXITCODE) { throw 'npm ci failed' } }
$env:VITE_API_BASE_URL = '/api'
npm.cmd run build
if ($LASTEXITCODE) { throw 'Frontend build failed' }
Pop-Location

Step 'Publishing the API (Release)'
dotnet publish WebApi/WebApi.csproj -c Release -o .local-publish /p:UseAppHost=false --nologo -v q
if ($LASTEXITCODE) { throw 'dotnet publish failed' }
New-Item -ItemType Directory -Force .local-publish/wwwroot | Out-Null
Copy-Item frontend/dist/* .local-publish/wwwroot -Recurse -Force

Step 'Starting containers'
docker compose -f docker-compose.local.yml up -d --build --remove-orphans
if ($LASTEXITCODE) { throw 'docker compose failed' }

Step 'Waiting for the API'
$health = $null
for ($i = 0; $i -lt 60 -and -not $health; $i++) {
    try { $health = Invoke-RestMethod http://localhost:8080/health -TimeoutSec 3 } catch { Start-Sleep -Seconds 2 }
}
if (-not $health) { throw 'The API did not answer. See: docker compose -f docker-compose.local.yml logs app' }

Write-Host "`nHealth: $($health.status) ($(($health.checks | ForEach-Object { "$($_.name)=$($_.status)" }) -join ', '))" -ForegroundColor Green
Write-Host "TripTix:  http://localhost:8080" -ForegroundColor Green
Write-Host "Swagger:  http://localhost:8080/swagger" -ForegroundColor Green
Write-Host "Mailpit:  http://localhost:8025" -ForegroundColor Green
Write-Host "Stop:     docker compose -f docker-compose.local.yml down" -ForegroundColor Green
