[CmdletBinding()]
param(
    [Parameter(Mandatory)] [ValidateSet("windows-latest", "ubuntu-latest", "macos-latest")] [string] $OperatingSystem,
    [Parameter(Mandatory)] [ValidateRange(1, 8)] [int] $Count,
    [Parameter(Mandatory)] [string] $Directory,
    [Parameter(Mandatory)] [string] $Head
)
. "$PSScriptRoot/e2e-shard-common.ps1"
foreach ($name in @("GITHUB_REPOSITORY", "GITHUB_RUN_ID", "GITHUB_RUN_ATTEMPT", "GH_TOKEN")) {
    if (-not [Environment]::GetEnvironmentVariable($name)) { throw "Missing coordinator environment: $name" }
}
$endpoint = "repos/$env:GITHUB_REPOSITORY/actions/runs/$env:GITHUB_RUN_ID/attempts/$env:GITHUB_RUN_ATTEMPT/jobs?per_page=100"
# Peers get 10 minutes once every one of them has a runner. Time spent queued for a
# hosted runner does not count, but the whole wait stays bounded at 60 minutes.
$overallDeadline = [DateTime]::UtcNow.AddMinutes(60)
$deadline = $null
do {
    $response = & gh api $endpoint
    if ($LASTEXITCODE -ne 0) { throw "Unable to read current-attempt E2E peer status." }
    $jobs = ($response | ConvertFrom-Json).jobs
    if (Test-E2ePeersCompleted -Jobs $jobs -OperatingSystem $OperatingSystem -Count $Count) { break }
    $now = [DateTime]::UtcNow
    if ($null -eq $deadline -and (Test-E2ePeersStarted -Jobs $jobs -OperatingSystem $OperatingSystem -Count $Count)) {
        $deadline = $now.AddMinutes(10)
        Write-Host "All E2E peer jobs have started; waiting up to 10 minutes for them to finish."
    }
    if ($null -ne $deadline -and $now -ge $deadline) { throw "Timed out waiting for started E2E peer jobs to finish." }
    if ($now -ge $overallDeadline) { throw "Timed out waiting for queued E2E peer jobs to start and finish." }
    Start-Sleep -Seconds 5
} while ($true)
$pattern = "e2e-$env:GITHUB_RUN_ID-$env:GITHUB_RUN_ATTEMPT-$OperatingSystem-*"
# Artifacts uploaded seconds before peers complete can be briefly unlisted or return 404,
# so retry the whole exact-attempt download until every receipt is present.
$downloadDeadline = [DateTime]::UtcNow.AddMinutes(3)
do {
    if (Test-Path -LiteralPath $Directory) { Remove-Item -LiteralPath $Directory -Recurse -Force }
    & gh run download $env:GITHUB_RUN_ID --repo $env:GITHUB_REPOSITORY --pattern $pattern --dir $Directory
    $downloaded = $LASTEXITCODE -eq 0 -and
        @(Get-ChildItem -LiteralPath $Directory -Filter receipt.json -Recurse -File -ErrorAction SilentlyContinue).Count -eq $Count
    if ($downloaded) { break }
    if ([DateTime]::UtcNow -ge $downloadDeadline) { throw "Unable to download exact-attempt E2E coverage receipts." }
    Write-Host "Exact-attempt E2E receipts are not all available yet; retrying."
    Start-Sleep -Seconds 10
} while ($true)
& "$PSScriptRoot/verify-e2e-shards.ps1" -Directory $Directory -Count $Count -Head $Head
