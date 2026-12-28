<#
.SYNOPSIS
Switches to a finished phase for a demo. It never writes code.
.EXAMPLE
pwsh scripts\demo\switch-phase.ps1 3
#>
[CmdletBinding()]
param([Parameter(Mandatory)] [ValidateRange(0, 10)] [int] $Number)

. (Join-Path $PSScriptRoot 'common.ps1')
$watch = [Diagnostics.Stopwatch]::StartNew()

try {
    $phases = Get-Phases
    $phase = $phases | Where-Object number -eq $Number

    # All checks come first, so a problem leaves everything as it was.
    if (-not (Test-Branch $phase.branch)) {
        $built = ($phases | Where-Object { Test-Branch $_.branch }).number -join ', '
        throw "Phase $Number ($($phase.title)) isn't built yet. Built: $built"
    }
    Assert-NoChanges
    Assert-Settings $phase
    Assert-Docker

    # Services that only a later phase needs are stopped. Their data stays.
    $known = (Invoke-Checked 'Reading docker-compose.yml' docker @('compose', 'config', '--services')) -split '\s+'
    $extra = @($phases.services | Select-Object -Unique | Where-Object { $_ -in $known -and $_ -notin $phase.services })
    if ($extra) { $null = Invoke-Checked 'Stopping services' docker (@('compose', 'stop') + $extra) }

    $current = Invoke-Checked 'Reading the branch' git @('branch', '--show-current')
    if ($current -ne $phase.branch) { $null = Invoke-Checked 'Switching' git @('switch', $phase.branch) }
    Write-Host "Branch:   $($phase.branch)"

    $null = Invoke-Checked 'Building' dotnet @('build', 'EnterpriseRag.slnx', '--verbosity', 'quiet')
    Write-Host 'Build:    done'

    Set-PhaseTag $phase
    $null = Invoke-Checked 'Starting services (run scripts\demo\prepare.ps1 if an image is missing)' docker `
        (@('compose', 'up', '--detach', '--no-build', '--wait', '--wait-timeout', '90') + $phase.services)

    # Qdrant's image has no health check, so its ready address is asked directly.
    $address = (Invoke-Checked 'Finding Qdrant' docker @('compose', 'port', 'qdrant', '6333'))
    $null = Invoke-RestMethod "http://$address/readyz" -MaximumRetryCount 10 -RetryIntervalSec 1
    Write-Host "Services: $($phase.services -join ', ')"
    Write-Host ("Ready in {0:0} seconds`n" -f $watch.Elapsed.TotalSeconds)

    Get-Content (Join-Path $Root ('docs\rag-post-rag\demo\phase-{0:00}.md' -f $Number))
}
catch {
    Write-Host "Stopped: $($_.Exception.Message)"
    exit 1
}
