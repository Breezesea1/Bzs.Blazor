[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Shard,
    [ValidateSet("Debug", "Release")][string]$Configuration = "Release"
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "release-evidence.ps1")

if ($env:BZS_UPDATE_VISUAL_BASELINES -eq "1") {
    throw "Refusing to run browser checks in baseline update mode."
}

$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root "tests/Bzs.Blazor.BrowserTests"
$output = Join-Path $root "artifacts/browser-checks/$Shard"
$filters = Get-BrowserShardFilters
if ($Shard -ne "matrix" -and !$filters.Contains($Shard)) {
    throw "Unknown browser shard '$Shard'."
}

Invoke-LocalCandidateChecks {
    if ($Shard -eq "matrix") {
        & pwsh -NoProfile -File (Join-Path $project "run-browser-matrix.ps1") `
            -Configuration $Configuration -NoBuild -ArtifactsDirectory $output
        if ($LASTEXITCODE -ne 0) { throw "Linux browser matrix failed." }
        return
    }

    $filter = $filters[$Shard]
    & dotnet test $project --configuration $Configuration --no-build --no-restore `
        --filter $filter --results-directory $output --logger "trx;LogFileName=browser.trx"
    if ($LASTEXITCODE -ne 0) { throw "Browser shard '$Shard' failed." }
    Read-ReleaseTestEvidence (Join-Path $output "browser.trx")
}
