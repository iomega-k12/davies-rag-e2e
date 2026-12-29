<#
.SYNOPSIS
Creates the customer database and the chat database: passwords, container, tables, invented data and the logins. Safe to run again.
.PARAMETER Reset
Deletes the customer database first. The dates are then counted from today again. Chats and preferences stay.
.EXAMPLE
pwsh scripts\database\initialize.ps1
#>
[CmdletBinding()]
param([switch] $Reset)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$envFile = Join-Path $root '.env'

# Letters and digits only: other characters can have a meaning in .env, in Docker Compose or in SQL.
function New-Password {
    $sets = 'ABCDEFGHJKLMNPQRSTUVWXYZ', 'abcdefghijkmnopqrstuvwxyz', '23456789'
    $pick = { param($from) $from[[Security.Cryptography.RandomNumberGenerator]::GetInt32($from.Length)] }
    # SQL Server wants three kinds of characters, so there is at least one of each.
    -join (@($sets | ForEach-Object { & $pick $_ }) + @(1..29 | ForEach-Object { & $pick (-join $sets) }))
}

# Existing values are never changed. No value is ever printed.
function Add-MissingPasswords {
    if (-not (Test-Path $envFile)) { throw 'There is no .env file. Copy .env.example to .env and fill in your values first.' }
    $filled = Get-Content $envFile | Where-Object { $_ -match '^\s*[A-Z0-9_]+\s*=\s*"?[^"\s]' } | ForEach-Object { ($_ -split '=', 2)[0].Trim() }
    $missing = @('SQL_SA_PASSWORD', 'SQL_READER_PASSWORD', 'SQL_APP_PASSWORD' | Where-Object { $_ -notin $filled })
    if (-not $missing) { Write-Host 'Passwords: already in .env'; return }

    # An empty setting would stand before the new one, and names must not appear twice.
    $lines = @(Get-Content $envFile | Where-Object { ($_ -split '=', 2)[0].Trim() -notin $missing })
    $lines += '', '# Databases, created by scripts\database\initialize.ps1'
    $lines += $missing | ForEach-Object { "$_=$(New-Password)" }
    Set-Content $envFile $lines
    Write-Host "Passwords: added $($missing -join ', ') to .env"
}

function Invoke-Docker([string] $What, [string[]] $Arguments) {
    $output = docker @Arguments 2>&1 | Out-String
    if ($LASTEXITCODE -ne 0) { throw "$What failed:`n$($output.Trim())" }
    $output.Trim()
}

# The scripts are mounted into the container. sqlcmd is part of the image, and finds the passwords in its environment.
function Invoke-Script([string] $Name) {
    $command = 'SQLCMDPASSWORD="$MSSQL_SA_PASSWORD" /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -i "/database/$0"'
    Invoke-Docker "Running $Name" @('compose', 'exec', '-T', 'sqlserver', 'bash', '-c', $command, $Name) |
        Where-Object { $_ } | ForEach-Object { ($_ -split "`r?`n") -notmatch '^Changed database context' } | Write-Host
}

# The SQL Server container doesn't know this password, or it would have to start again in every phase.
# Docker takes it from the environment of this script, so it is never part of a command.
function Invoke-AppLoginScript {
    $line = Get-Content $envFile | Where-Object { $_ -match '^\s*SQL_APP_PASSWORD\s*=' } | Select-Object -First 1
    $env:SQL_APP_PASSWORD = ($line -split '=', 2)[1].Trim().Trim('"')
    try {
        $container = Invoke-Docker 'Finding SQL Server' @('compose', 'ps', '--quiet', 'sqlserver')
        $command = 'SQLCMDPASSWORD="$MSSQL_SA_PASSWORD" /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -i /database/05-assistant-login.sql'
        $null = Invoke-Docker 'Running 05-assistant-login.sql' @('exec', '--env', 'SQL_APP_PASSWORD', $container, 'bash', '-c', $command)
    }
    finally { Remove-Item Env:SQL_APP_PASSWORD }
}

Push-Location $root
try {
    docker info *> $null
    if ($LASTEXITCODE -ne 0) { throw 'Docker is not running. Start Docker Desktop first.' }

    Add-MissingPasswords
    $null = Invoke-Docker 'Starting SQL Server' @('compose', 'up', '--detach', '--wait', '--wait-timeout', '120', 'sqlserver')
    Write-Host 'SQL Server: ready'

    if ($Reset) { Invoke-Script 'reset.sql' }
    Invoke-Script '01-schema.sql'
    Invoke-Script '02-seed.sql'
    Invoke-Script '03-reader-login.sql'
    Write-Host 'Customer database: ready'

    Invoke-Script '04-assistant-schema.sql'
    Invoke-AppLoginScript
    Write-Host 'Chat database: ready'
}
catch {
    Write-Host "Stopped: $($_.Exception.Message)"
    exit 1
}
finally { Pop-Location }
