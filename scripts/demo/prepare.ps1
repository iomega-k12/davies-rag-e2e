<#
.SYNOPSIS
Prepares all finished phases before a demo: downloads and builds everything, then returns to the branch you were on.
.EXAMPLE
pwsh scripts\demo\prepare.ps1
#>
[CmdletBinding()]
param()

. (Join-Path $PSScriptRoot 'common.ps1')
$start = $null

try {
    Assert-NoChanges
    Assert-Docker
    $start = Invoke-Checked 'Reading the branch' git @('branch', '--show-current')
    if (-not $start) { throw 'Switch to a branch first. A single commit is checked out now.' }

    foreach ($phase in Get-Phases) {
        $name = 'Phase {0}: {1}' -f $phase.number, $phase.title
        if (-not (Test-Branch $phase.branch)) { Write-Host "$name - not built yet"; continue }

        Assert-Settings $phase
        $null = Invoke-Checked "$name, switching" git @('switch', $phase.branch)
        $null = Invoke-Checked "$name, building" dotnet @('build', 'EnterpriseRag.slnx', '--verbosity', 'quiet')

        Set-PhaseTag $phase
        $null = Invoke-Checked "$name, downloading images" docker (@('compose', 'pull', '--ignore-buildable', '--include-deps', '--policy', 'missing') + $phase.services)
        $own = @($phase.services | Where-Object { $_ -in 'api', 'ui' })
        if ($own) { $null = Invoke-Checked "$name, building images" docker (@('compose', 'build', '--with-dependencies') + $own) }
        Write-Host "$name - ready"
    }
}
catch {
    Write-Host "Stopped: $($_.Exception.Message)"
    $failed = $true
}
finally {
    if ($start) {
        git -C $Root switch --quiet $start
        Write-Host "Back on branch: $(git -C $Root branch --show-current)"
    }
}
if ($failed) { exit 1 }
