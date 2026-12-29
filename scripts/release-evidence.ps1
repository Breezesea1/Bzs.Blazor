# Collect actual test outcomes for the candidate. Test filters and a zero
# process exit code alone cannot distinguish a passing run from zero matches.
function Read-ReleaseTestEvidence {
    param([string]$Path, [string[]]$Required = @(), [Collections.Generic.List[string]]$ExecutedNames)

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
    if ($null -ne $ExecutedNames) {
        foreach ($result in $results) {
            $ExecutedNames.Add($result.GetAttribute("testName"))
        }
    }
    return "$($passed.Count) passed, $($skipped.Count) skipped"
}

function Get-BrowserShardFilters {
    # Each inventory batch visits the entire batch in both languages and on both hosts.
    # Keep the two xUnit host collections together so they can overlap on each runner.
    $inventory = "FullyQualifiedName~.CatalogInventory"
    $filters = [ordered]@{}
    $navigation = $inventory
    foreach ($batch in 0..3) {
        $filters["catalog-$batch"] = "$inventory&DisplayName~batch: $batch"
        $navigation += "&DisplayName!~batch: $batch"
    }
    $filters["catalog-navigation"] = $navigation

    # Mix the two host collections on every runner. The first matching filter owns
    # each case and the final group covers new tests automatically.
    $groups = [ordered]@{
        navigation = @("Navigation", "FormsAndFeedback", "DesignScale", "Collection")
        optics = @("Optical", "Glass", "Graphics", "Material", "Effects")
        inputs = @("Reference", "Forms", "Choice", "Chronos", "Entry")
        workflows = @("Grid", "Productivity", "DemoSmoke", "Structure", "CommandControls")
    }
    $remaining = "FullyQualifiedName!~.CatalogInventory"
    foreach ($group in $groups.GetEnumerator()) {
        $include = $group.Value | ForEach-Object { "FullyQualifiedName~$_" }
        $filters[$group.Key] = "$remaining&($($include -join '|'))"
        foreach ($name in $group.Value) {
            $remaining += "&FullyQualifiedName!~$name"
        }
    }
    $filters["other"] = $remaining
    foreach ($key in @($filters.Keys)) {
        $filters[$key] = "FullyQualifiedName!~VisualRegressionTests&($($filters[$key]))"
    }
    return $filters
}

function Assert-BrowserCoverage {
    param([string[]]$Discovered, [string[]]$Reported)

    if (!$Discovered.Count) { throw "Browser discovery returned no tests." }
    $difference = @(Compare-Object -ReferenceObject $Discovered -DifferenceObject $Reported -CaseSensitive)
    if ($difference.Count) {
        $sample = ($difference | Select-Object -First 10 | ForEach-Object {
            "$($_.SideIndicator) $($_.InputObject)"
        }) -join [Environment]::NewLine
        throw "Browser discovery and shard results differ (<= missing, => unexpected or repeated):`n$sample"
    }
}

function Assert-ReleaseStage {
    param([System.Collections.IDictionary]$Evidence, [string]$Stage, [string]$Candidate,
        [string]$Configuration, [string]$Version, [string[]]$Hashes, [long]$FrameworkBudget)

    if ($Evidence.Stage -ne $Stage -or $Evidence.Candidate -cne $Candidate -or
        $Evidence.Configuration -ne $Configuration -or $Evidence.Version -cne $Version -or
        ($Evidence.Hashes -join ",") -cne ($Hashes -join ",")) {
        throw "The $Stage results belong to a different release candidate."
    }
    if ($Stage -ne "pack") {
        foreach ($runtime in "trimmed", "aot") {
            $size = [long]$Evidence.FrameworkSizes["$Stage $runtime"]
            if ($size -le 0 -or $size -gt $FrameworkBudget) {
                throw "Missing or out-of-budget $Stage $runtime publication evidence."
            }
        }
    }
}

function Get-SolutionTestEvidence {
    param([string]$Directory, [string]$Suite)

    $reports = @(Get-ChildItem -LiteralPath $Directory -File -Filter "*.trx" | Where-Object {
        Select-String -LiteralPath $_.FullName -SimpleMatch "testName=`"$Suite." -Quiet
    })
    if ($reports.Count -ne 1) {
        throw "Expected one test report for $Suite, found $($reports.Count)."
    }
    "$Suite — $(Read-ReleaseTestEvidence $reports[0].FullName)"
}

function Get-ConsumerTestEvidence {
    param([string]$Directory, [ValidateSet("core", "combined")][string]$Combination)

    $reports = if ($Combination -eq "core") {
        "consumer-source", "consumer-core-boundary", "consumer-published", "consumer-published-navigation"
    }
    else {
        "integrity-build-core", "integrity-build-effects", "consumer-effects",
        "integrity-publish-core", "integrity-publish-effects", "consumer-published-navigation-effects"
    }
    foreach ($name in $reports) {
        Get-PackageTestEvidence $name (Join-Path $Directory "$name.trx")
    }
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
    param([string]$Directory, [string[]]$Targets, [switch]$RequirePlaywrightTargets)

    foreach ($target in $Targets) {
        $path = Join-Path $Directory $target "browser-matrix-$target.trx"
        if (Test-Path -LiteralPath $path -PathType Leaf) {
            "$target — $(Read-ReleaseTestEvidence $path 'RequestedBrowserTargetRunsInteractiveAutoCatalogWorkflow')"
        }
        elseif ($target -eq "chromium" -or ($RequirePlaywrightTargets -and $target -notin "chrome", "msedge")) {
            throw "Required $target matrix result is missing."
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
