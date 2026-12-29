<#
.SYNOPSIS
Starts the whole system: checks .env, creates the local passwords, builds the images and waits until everything is ready. Safe to run again.
.DESCRIPTION
Starts SQL Server too, and so accepts its licence terms for development and demos.
.EXAMPLE
pwsh scripts\setup.ps1
#>
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$envFile = Join-Path $root '.env'
. (Join-Path $PSScriptRoot 'passwords.ps1')

# Compares names, and looks for the "<...>" of .env.example. A value is never printed.
function Assert-AzureSettings {
    if (-not (Test-Path $envFile)) {
        Copy-Item (Join-Path $root '.env.example') $envFile
        throw 'Created .env. Fill in your Azure endpoint and key, then run this again.'
    }
    $filled = Get-Content $envFile | Where-Object { $_ -match '^\s*[A-Z0-9_]+\s*=\s*"?[^"\s<]' -and $_ -notmatch '<' } | ForEach-Object { ($_ -split '=', 2)[0].Trim() }
    $missing = @('AZURE_OPENAI_ENDPOINT', 'AZURE_OPENAI_API_KEY', 'AZURE_OPENAI_CHAT_DEPLOYMENT', 'AZURE_OPENAI_EMBEDDING_DEPLOYMENT', 'AZURE_OPENAI_GUARD_DEPLOYMENT' |
        Where-Object { $_ -notin $filled })
    if ($missing) { throw "Missing in .env: $($missing -join ', ')" }
    if ('SERPER_API_KEY' -notin $filled) { Write-Host 'Online search: off, because SERPER_API_KEY is empty. Everything else works.' }
}

Push-Location $root
try {
    docker info *> $null
    if ($LASTEXITCODE -ne 0) { throw 'Docker is not running. Start Docker Desktop first.' }

    Assert-AzureSettings
    Add-MissingPasswords

    Write-Host 'Building and starting. The first time this takes several minutes.'
    docker compose up --detach --build ui
    if ($LASTEXITCODE -ne 0) { throw 'Something did not start. See the message above, then: docker compose ps --all' }
    docker compose up --detach --no-build --no-deps --wait --wait-timeout 120 api ui
    if ($LASTEXITCODE -ne 0) { throw 'The assistant did not get ready. See: docker compose logs api' }
    Write-Host "`nReady: http://127.0.0.1:3000"
    Write-Host 'Users: maria.lopez (US), lukas.weber (EU), ananya.rao (executive)'
}
catch {
    Write-Host "Stopped: $($_.Exception.Message)"
    exit 1
}
finally { Pop-Location }
