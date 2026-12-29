<#
.SYNOPSIS
Checks in about a minute that the running system works from end to end. It asks a few real questions, so it calls Azure.
.EXAMPLE
pwsh scripts\smoke-test.ps1
#>
[CmdletBinding()]
param([string] $Address = 'http://127.0.0.1:3000')

$ErrorActionPreference = 'Stop'
$script:failed = 0

# Everything goes through the UI's address, as in a browser.
function Send([string] $Method, [string] $Path, $Body) {
    $request = @{ Uri = "$Address$Path"; Method = $Method; SkipHttpErrorCheck = $true; TimeoutSec = 60; StatusCodeVariable = 'status' }
    if ($Body) { $request.Body = $Body | ConvertTo-Json; $request.ContentType = 'application/json' }
    $content = Invoke-RestMethod @request
    [pscustomobject]@{ Status = $status; Content = $content }
}

function Ask([string] $User, [string] $Chat, [string] $Text) { Send Post "/api/users/$User/chats/$Chat/messages" @{ text = $Text } }

function Test-Step([string] $Name, [scriptblock] $Check) {
    $watch = [Diagnostics.Stopwatch]::StartNew()
    try { $passed = [bool](& $Check) } catch { $passed = $false }
    if (-not $passed) { $script:failed++ }
    Write-Host ('{0,-7} {1,5:0.0} s  {2}' -f ($passed ? 'Passed' : 'FAILED'), $watch.Elapsed.TotalSeconds, $Name)
}

$question = 'What is the deductible for hail in the home policy?'
$profit = 'What was the net profit in 2025?'
$chat = [guid]::NewGuid()

Test-Step 'The user interface loads' { (Send Get '/').Content -match 'Customer Assistant' }
Test-Step 'A known user can sign in' { (Send Post '/api/sign-in' @{ userId = 'maria.lopez' }).Content.group -eq 'US business user' }
Test-Step 'An unknown user is refused' { (Send Post '/api/sign-in' @{ userId = 'nobody' }).Status -eq 404 }
Test-Step 'Whole reply: right figure, with a source' {
    $reply = (Ask 'maria.lopez' $chat $question).Content
    $reply.text -match '2,500' -and $reply.details.sources.Count -gt 0
}
Test-Step 'Stream: steps first, then the text, then "done"' {
    $body = @{ text = $question } | ConvertTo-Json
    $stream = (Invoke-WebRequest "$Address/api/users/maria.lopez/chats/$([guid]::NewGuid())/messages/stream" -Method Post -Body $body -ContentType 'application/json' -TimeoutSec 60).Content
    $text = $stream -is [byte[]] ? [Text.Encoding]::UTF8.GetString($stream) : $stream
    $names = [regex]::Matches($text, '(?m)^event: (\w+)') | ForEach-Object { $_.Groups[1].Value }
    $names[0] -eq 'step' -and $names -contains 'text' -and $names[-1] -eq 'done'
}
Test-Step 'The chat was saved' { (Send Get "/api/users/maria.lopez/chats/$chat").Content.messages.Count -eq 2 }
Test-Step "Another user can't read it" { (Send Get "/api/users/lukas.weber/chats/$chat").Status -eq 404 }
# In this order, the executive's answer is already in the cache when the US user asks the same.
Test-Step 'The executive learns the net profit' { (Ask 'ananya.rao' ([guid]::NewGuid()) $profit).Content.text -match '150' }
Test-Step "The US user doesn't" {
    $reply = (Ask 'maria.lopez' ([guid]::NewGuid()) $profit).Content
    $reply.details.status -eq 'declined' -and $reply.text -notmatch '150'
}
Test-Step 'The executive gets claims from the database' { (Ask 'ananya.rao' ([guid]::NewGuid()) 'Which claims are in review?').Content.text -match 'CLM-' }

Write-Host ($script:failed ? "`n$script:failed failed. See: docker compose logs api" : "`nEverything works.")
exit ($script:failed ? 1 : 0)
