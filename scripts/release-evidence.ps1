# Collect actual test outcomes for the candidate. Test filters and a zero
# process exit code alone cannot distinguish a passing run from zero matches.
function Read-ReleaseTestEvidence {
    param([string]$Path, [string[]]$Required = @())

    [xml]$report = Get-Content -Raw -LiteralPath $Path -ErrorAction Stop
    $results = $report.SelectNodes("/*[local-name()='TestRun']/*[local-name()='Results']/*[local-name()='UnitTestResult']")
    $passed = @($results | Where-Object { $_.GetAttribute("outcome") -eq "Passed" })
    $skipped = @($results | Where-Object { $_.GetAttribute("outcome") -eq "NotExecuted" })
    if (!$passed.Count) {
        throw "Test report '$Path' contains no passed tests."
    }
    if ($passed.Count + $skipped.Count -ne $results.Count) {
        throw "Test report '$Path' includes an unsuccessful execution."
    }

    $names = @($passed | ForEach-Object { $_.GetAttribute("testName") })
    foreach ($name in $Required) {
        if (!($names | Where-Object { $_.EndsWith(".$name", [StringComparison]::Ordinal) })) {
            throw "Test report '$Path' has no passing result for '$name'."
        }
    }
    return "$($passed.Count) passed, $($skipped.Count) skipped"
}

function Get-PackageTestEvidence {
    param([string]$Name, [string]$Path)

    $optical = @(
        "InstalledControlsPreserveTheEditAndGridContext(glassEnabled: True)",
        "InstalledControlsPreserveTheEditAndGridContext(glassEnabled: False)")
    $integrity = "PublishedPackageStaticAssetsMatchEndpointIntegrityMetadata"
    $required = switch -Wildcard ($Name) {
        "consumer-source" {
            $integrity
            "PublishedPackageConsumerExercisesAllRenderModesAndRuntimeAssets"
            "CoreFormRendersNativeFieldsAndPostsWithJavaScriptDisabled"
            "CoreFormValidatesAndSubmitsInInteractiveRenderModes"
        }
        "consumer-published" {
            $integrity
            "PublishedPackageConsumerExercisesAllRenderModesAndRuntimeAssets"
        }
        "consumer-core-boundary" {
            $optical
            "CoreOnlyConsumerRunsWithoutRequestingEffectsOrExternalAssets"
            "MigratedReviewArchiveAcceptsOrDeclinesEachGridChangeIndependently"
            'InstalledExportsMatchThePreviewUnderTheHostStylePolicy(kind: "typed", ribbon: False)'
            'InstalledExportsMatchThePreviewUnderTheHostStylePolicy(kind: "external", ribbon: False)'
            'InstalledExportsMatchThePreviewUnderTheHostStylePolicy(kind: "typed", ribbon: True)'
            'InstalledExportsMatchThePreviewUnderTheHostStylePolicy(kind: "external", ribbon: True)'
            'ScopedExportKeepsBrandAcrossModeChangesAndIsolatesNestedProviders(kind: "typed")'
            'ScopedExportKeepsBrandAcrossModeChangesAndIsolatesNestedProviders(kind: "external")'
        }
        "consumer-effects" {
            $optical
            'OptionalHaloLoadsLocalResourcesOnFirstUse(runtime: "server")'
            'OptionalHaloLoadsLocalResourcesOnFirstUse(runtime: "wasm")'
            'OptionalHaloLoadsLocalResourcesOnFirstUse(runtime: "auto")'
            "ExportedGraphicsRenderTheEditedSceneWithLocalAssets"
            "ExportedInteractiveSceneRetainsItsSettingsAndRespondsToKeyboardCommands"
            "ExportedOpticalStageKeepsItsSharedSourceAlignedThroughScrollAndReducedMotion"
            "MissingOptionalHaloStylesheetLeavesTheCardUsable"
            "GalleryReferenceActivatesPackagedGraphicsAndKeepsKeyboardNavigationWithReducedMotion"
        }
        "consumer-published-navigation*" {
            "TrimmedConsumerRemainsInteractiveAfterNavigation"
            "AotConsumerRemainsInteractiveAfterNavigation"
        }
        "integrity-*" { $integrity }
        default { throw "No acceptance checks registered for '$Name'." }
    }
    "$Name — $(Read-ReleaseTestEvidence $Path $required)"
}

function Get-MatrixTestEvidence {
    param([string]$Directory, [string[]]$Targets)

    foreach ($target in $Targets) {
        $path = Join-Path $Directory $target "browser-matrix-$target.trx"
        if (Test-Path -LiteralPath $path -PathType Leaf) {
            "$target — $(Read-ReleaseTestEvidence $path 'RequestedBrowserTargetRunsInteractiveAutoCatalogWorkflow')"
        }
        elseif ($target -eq "chromium") {
            throw "Required Chromium matrix result is missing."
        }
        else {
            "$target — skipped (no target report)"
        }
    }
}

function Assert-ComponentAssets {
    param([string]$Project, [string[]]$Entries, [switch]$IncludeStyles)

    $root = Split-Path -Parent (Resolve-Path -LiteralPath $Project).Path
    $components = Join-Path $root "Components"
    foreach ($file in Get-ChildItem -LiteralPath $components -File -Recurse) {
        # Core isolated styles ship in the generated bundle. Optional styles
        # are requested individually, like the collocated JavaScript modules.
        if ($file.Name -like "*.razor.js" -or ($IncludeStyles -and $file.Name -like "*.razor.css")) {
            $relative = [IO.Path]::GetRelativePath($root, $file.FullName).Replace("\", "/")
            if ($Entries -cnotcontains "staticwebassets/$relative") {
                throw "Package for '$Project' is missing component asset '$relative'."
            }
        }
    }
}

function Invoke-LocalCandidateChecks {
    param([scriptblock]$Action)

    # Interactive runs can opt into a pre-existing host. A release must start
    # its own Demo, then install and test just the packages produced here.
    # PowerShell can coerce $null to an empty string for a .NET string
    # parameter. A missing browser target selects Chromium, an empty one fails.
    $previous = @{}
    try {
        foreach ($name in @("BROWSER", "BZS_CHOICE_EVIDENCE", "BZS_UPGRADE_STAGE",
                "BZS_DEMO_BASE_URL", "BZS_BROWSER_MATRIX_TARGET", "BZS_BROWSER_ARTIFACTS",
                "BZS_PACKAGE_CONSUMER_BASE_URL", "BZS_PACKAGE_CONSUMER_RUNTIMES",
                "BZS_PACKAGE_PATH", "BZS_PACKAGE_STATIC_WEB_ASSETS_MANIFEST",
                "BZS_EFFECTS_PACKAGE_COMBINATION", "BZS_GRAPHICS_COST", "BZS_GRAPHICS_COST_TRACE_DIR")) {
            $previous[$name] = [Environment]::GetEnvironmentVariable($name)
            [Environment]::SetEnvironmentVariable($name, [NullString]::Value)
        }
        & $Action
    }
    finally {
        foreach ($entry in $previous.GetEnumerator()) {
            [Environment]::SetEnvironmentVariable($entry.Key, ($entry.Value ?? [NullString]::Value))
        }
    }
}
