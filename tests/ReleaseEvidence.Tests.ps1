# Run with pwsh -NoProfile -File tests/ReleaseEvidence.Tests.ps1.
# No browsers, packages or pre-existing reports are needed.
Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot ".." "scripts" "release-evidence.ps1")

function Assert-RejectedEvidence {
    param([scriptblock]$Read, [string]$Reason)
    try {
        & $Read | Out-Null
    }
    catch {
        if (!$_.Exception.Message.Contains($Reason, [StringComparison]::Ordinal)) { throw }
        return
    }
    throw "Accepted a test run that should have failed for '$Reason'."
}

# The suite selects Chromium only for an absent target. Setting an empty value
# can silently select another execution path in the test host.
$keys = "BZS_DEMO_BASE_URL", "BZS_BROWSER_MATRIX_TARGET", "BZS_UPGRADE_STAGE"
$previous = @{}
foreach ($key in $keys) {
    $previous[$key] = [Environment]::GetEnvironmentVariable($key)
}
try {
    $env:BZS_DEMO_BASE_URL = "http://127.0.0.1:1/stale"
    $env:BZS_UPGRADE_STAGE = "legacy"
    Remove-Item Env:BZS_BROWSER_MATRIX_TARGET -ErrorAction SilentlyContinue
    Assert-RejectedEvidence {
        Invoke-LocalCandidateChecks {
            foreach ($key in $keys) {
                if ($null -ne [Environment]::GetEnvironmentVariable($key)) {
                    throw "Inherited a value for $key."
                }
            }
            throw "Simulated suite failure."
        }
    } "Simulated suite failure."
    if ($env:BZS_DEMO_BASE_URL -cne "http://127.0.0.1:1/stale" -or
        $env:BZS_UPGRADE_STAGE -cne "legacy" -or
        $null -ne [Environment]::GetEnvironmentVariable("BZS_BROWSER_MATRIX_TARGET")) {
        throw "The release gate did not restore the original environment."
    }
}
finally {
    foreach ($entry in $previous.GetEnumerator()) {
        [Environment]::SetEnvironmentVariable($entry.Key, ($entry.Value ?? [NullString]::Value))
    }
}

$report = New-TemporaryFile
try {
    '<TestRun><Results /></TestRun>' | Set-Content -LiteralPath $report.FullName
    Assert-RejectedEvidence { Read-ReleaseTestEvidence $report.FullName } "no passed"
    $trimmed = "TrimmedConsumerRemainsInteractiveAfterNavigation"
    $aot = "AotConsumerRemainsInteractiveAfterNavigation"
    foreach ($outcome in "NotExecuted", "Failed", "Passed") {
        @"
<TestRun xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010">
  <Results>
    <UnitTestResult testName="Consumer.$trimmed" outcome="Passed" />
    <UnitTestResult testName="Consumer.$aot" outcome="$outcome" />
  </Results>
</TestRun>
"@ | Set-Content -LiteralPath $report.FullName
        $read = { Get-PackageTestEvidence "consumer-published-navigation-effects" $report.FullName }
        switch ($outcome) {
            "NotExecuted" { Assert-RejectedEvidence $read $aot }
            "Failed" { Assert-RejectedEvidence $read "unsuccessful execution" }
            "Passed" {
                if ((& $read) -notlike "*2 passed, 0 skipped") { throw "Incorrect totals." }
            }
        }
    }
}
finally {
    Remove-Item -LiteralPath $report.FullName
}

Write-Host "Release evidence checks passed."
