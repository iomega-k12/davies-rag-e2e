# Shared by setup.ps1 and database\initialize.ps1. $envFile is the path of .env.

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
    $lines += '', '# Databases, created by a script'
    $lines += $missing | ForEach-Object { "$_=$(New-Password)" }
    Set-Content $envFile $lines
    Write-Host "Passwords: added $($missing -join ', ') to .env"
}
