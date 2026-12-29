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

. (Join-Path $PSScriptRoot '..\passwords.ps1')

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

Push-Location $root
try {
    docker info *> $null
    if ($LASTEXITCODE -ne 0) { throw 'Docker is not running. Start Docker Desktop first.' }

    Add-MissingPasswords
    $null = Invoke-Docker 'Starting SQL Server' @('compose', 'up', '--detach', '--wait', '--wait-timeout', '120', 'sqlserver')
    Write-Host 'SQL Server: ready'

    if ($Reset) { Invoke-Script 'reset.sql' }
    # The same job as in "docker compose up". It runs all the scripts in this folder that have a number.
    $null = Invoke-Docker 'Creating the databases' @('compose', 'run', '--rm', '--no-deps', 'database-setup')
    Write-Host 'Customer database and chat database: ready'
}
catch {
    Write-Host "Stopped: $($_.Exception.Message)"
    exit 1
}
finally { Pop-Location }
