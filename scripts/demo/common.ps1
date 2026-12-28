# Shared by switch-phase.ps1 and prepare.ps1.

$script:Root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path

function Get-Phases { Get-Content -Raw (Join-Path $PSScriptRoot 'phases.json') | ConvertFrom-Json }

# Runs a program in the repository folder, and stops with its output if it fails.
function Invoke-Checked([string] $What, [string] $Program, [string[]] $Arguments) {
    Push-Location $script:Root
    try { $output = & $Program @Arguments 2>&1 | Out-String }
    finally { Pop-Location }
    if ($LASTEXITCODE -ne 0) { throw "$What failed:`n$($output.Trim())" }
    $output.Trim()
}

# A phase is built once its branch exists, here or on GitHub.
function Test-Branch([string] $Name) {
    foreach ($ref in "refs/heads/$Name", "refs/remotes/origin/$Name") {
        git -C $script:Root show-ref --verify --quiet $ref
        if ($LASTEXITCODE -eq 0) { return $true }
    }
    $false
}

# Changed files are never discarded or hidden. New files that Git doesn't know stay where they are.
function Assert-NoChanges {
    $changes = Invoke-Checked 'Reading the Git status' git @('status', '--porcelain', '--untracked-files=no')
    if ($changes) { throw "There are uncommitted changes. Commit or undo them first:`n$changes" }
}

# Compares names only. A value is never printed.
function Assert-Settings($Phase) {
    if ($Phase.settings.Count -eq 0) { return }
    $file = Join-Path $script:Root '.env'
    $filled = if (Test-Path $file) {
        Get-Content $file | Where-Object { $_ -match '^\s*([A-Z0-9_]+)\s*=\s*"?[^"\s]' } | ForEach-Object { ($_ -split '=', 2)[0].Trim() }
    }
    $missing = $Phase.settings | Where-Object { $_ -notin $filled }
    if ($missing) { throw "Phase $($Phase.number) needs these settings in .env: $($missing -join ', ')" }
}

function Assert-Docker {
    docker info *> $null
    if ($LASTEXITCODE -ne 0) { throw 'Docker is not running. Start Docker Desktop first.' }
}

# The images of each phase have their own tag, so switching doesn't rebuild them.
function Set-PhaseTag($Phase) { $env:PHASE_TAG = 'phase-{0:00}' -f $Phase.number }
