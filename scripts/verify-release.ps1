[CmdletBinding()]
param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Release",
    [string]$Version,
    [switch]$SkipVisualRegression,
    [switch]$IncludeVisualRegression,
    [switch]$SkipBrowserMatrix,
    [switch]$MeasureGraphics,
    [switch]$SkipAot,
    [ValidateSet("Full", "Pack", "Core", "Combined", "Collect")]
    [string]$Stage = "Full"
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "release-evidence.ps1")

if ($env:BZS_UPDATE_VISUAL_BASELINES -eq "1") {
    throw "Release verification refuses to run when BZS_UPDATE_VISUAL_BASELINES is exactly '1'. Unset it before running this script because release verification must not update visual baselines."
}

# Visual baselines are owned and captured by the pinned Linux CI environment
# (ADR-0029), so a non-Linux host cannot reproduce them. Comparing pixels there
# is advisory, not a correctness gate, so default the visual filter off outside
# Linux to keep a local run green instead of reporting font-metric drift. Linux
# hosts (and CI) keep the strict default, and -IncludeVisualRegression runs the
# advisory comparison on any host on request. -SkipVisualRegression always wins.
if (-not $IsLinux -and -not $SkipVisualRegression -and -not $IncludeVisualRegression) {
    Write-Warning ("Visual regression baselines are owned by the pinned Linux CI environment (ADR-0029) " +
        "and this host is not Linux, so the local pixel comparison is advisory. Skipping visual regression; " +
        "pass -IncludeVisualRegression to run it anyway.")
    $SkipVisualRegression = $true
}

$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path

function Join-NativePath {
    param(
        [Parameter(Mandatory = $true)][string]$BasePath,
        [Parameter(Mandatory = $true)][string[]]$Segments
    )

    $path = $BasePath
    foreach ($segment in $Segments) {
        $path = Join-Path $path $segment
    }

    return $path
}

$solutionPath = Join-Path $repositoryRoot "Bzs.Blazor.slnx"
$packageProject = Join-NativePath $repositoryRoot @("src", "Bzs.Blazor", "Bzs.Blazor.csproj")
$effectsProject = Join-NativePath $repositoryRoot @("src", "Bzs.Blazor.Effects", "Bzs.Blazor.Effects.csproj")
$consumerTemplate = Join-NativePath $repositoryRoot @("scripts", "package-consumer")
$effectsConsumerOverlay = Join-NativePath $repositoryRoot @("scripts", "package-effects", "consumer")
$consumerTestProject = Join-NativePath $repositoryRoot @("tests", "Bzs.Blazor.PackageConsumerTests", "Bzs.Blazor.PackageConsumerTests.csproj")
$browserTestProject = Join-NativePath $repositoryRoot @("tests", "Bzs.Blazor.BrowserTests", "Bzs.Blazor.BrowserTests.csproj")
$effectsTestFilter = "FullyQualifiedName~EffectsPackageSmokeTests|FullyQualifiedName~CompositionTests|FullyQualifiedName~MaterialPackageTests|FullyQualifiedName~UpgradePackageTests|FullyQualifiedName~OpticalGridPackageTests|FullyQualifiedName~LensTreatmentTests"
$exportProject = Join-NativePath $repositoryRoot @("scripts", "export-samples", "Bzs.Blazor.ExportSamples.csproj")
$releaseRoot = Join-NativePath $repositoryRoot @("artifacts", "release")
$ciChecks = Join-Path $repositoryRoot "artifacts/checks"
if ($Stage -ne "Full") {
    # A partial CI task must never replace the evidence from a complete local release.
    $releaseRoot = Join-Path $repositoryRoot "artifacts/ci-release"
    if (!$SkipVisualRegression -or $SkipAot -or $SkipBrowserMatrix -or $MeasureGraphics -or $env:BZS_GRAPHICS_COST -eq "1") {
        throw "CI requires the separate visual job and the full matrix and AOT checks."
    }
}
$packageDirectory = Join-Path $releaseRoot "packages"
$consumerRoot = Join-Path $releaseRoot "consumer"
$effectsConsumerRoot = Join-Path $releaseRoot "consumer-effects"
$consumerPackagesDirectory = Join-Path $releaseRoot "consumer-packages"
$publishDirectory = Join-Path $releaseRoot "publish"
$summaryPath = Join-Path $releaseRoot "verification-summary.md"
# Each package has its own allowance. Measurements and the previous limits are
# in docs/releases/0.10.0-preview.1.md.
$packageSizeBudgetBytes = 560KB
$symbolPackageSizeBudgetBytes = 352KB
$effectsSizeBudgetBytes = 88KB
$effectsSymbolSizeBudgetBytes = 40KB
$aotFrameworkSizeBudgetBytes = 41943040
$versionPattern = '^(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)(?:-[0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*)?$'

[xml]$packageProjectXml = Get-Content -Raw -LiteralPath $packageProject
$versionNodes = @($packageProjectXml.SelectNodes("/Project/PropertyGroup/Version"))
if ($versionNodes.Count -ne 1 -or [string]::IsNullOrWhiteSpace($versionNodes[0].InnerText)) {
    throw "The package project must define exactly one non-empty Version property."
}

$projectVersion = $versionNodes[0].InnerText.Trim()
if ([string]::IsNullOrEmpty($Version)) {
    $Version = $projectVersion
}
elseif ($Version -cne $projectVersion) {
    throw "Requested version '$Version' must match the package project's Version '$projectVersion'."
}

if ($Version -notmatch $versionPattern) {
    throw "Version '$Version' must be a normalized semantic version such as '1.2.3' or '1.2.3-preview.1'."
}

[xml]$effectsProjectXml = Get-Content -Raw -LiteralPath $effectsProject
$effectsVersionNodes = @($effectsProjectXml.SelectNodes("/Project/PropertyGroup/Version"))
if ($effectsVersionNodes.Count -ne 1 -or $effectsVersionNodes[0].InnerText.Trim() -cne $Version) {
    throw "The Effects project must declare the same Version '$Version' as core."
}

function Assert-RepositoryPath {
    param([Parameter(Mandatory = $true)][string]$Path)

    $fullPath = [IO.Path]::GetFullPath($Path)
    $rootWithSeparator = $repositoryRoot.TrimEnd([IO.Path]::DirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
    if (-not $fullPath.StartsWith($rootWithSeparator, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Refusing to modify a path outside the repository: $fullPath"
    }

    return $fullPath
}

function Reset-Directory {
    param([Parameter(Mandatory = $true)][string]$Path)

    $fullPath = Assert-RepositoryPath $Path
    if (Test-Path -LiteralPath $fullPath) {
        Remove-Item -LiteralPath $fullPath -Recurse -Force
    }

    New-Item -ItemType Directory -Path $fullPath | Out-Null
    return $fullPath
}

function Get-CandidateIdentity {
    # Include new sources before the candidate is committed. Exclude generated
    # outputs using the same ignore rules as the working tree. The release
    # report itself lives outside the inputs so it can quote this digest.
    $head = git -C $repositoryRoot rev-parse --verify HEAD 2>$null
    if ($LASTEXITCODE -ne 0) {
        return "Source archive without a Git revision. Identify the local build by its package hashes."
    }

    $inputs = @("src", "site", "tests", "scripts", "docs/releases", "docs/migration",
        "global.json", "Bzs.Blazor.slnx",
        "Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props", "README.md", "LICENSE")
    $paths = git -C $repositoryRoot -c core.quotepath=false ls-files --cached --others --exclude-standard -- @inputs
    if ($LASTEXITCODE -ne 0 -or !$paths) {
        throw "Cannot identify the candidate build inputs."
    }
    $manifest = foreach ($relative in ($paths | Sort-Object -CaseSensitive -Unique)) {
        $path = Join-Path $repositoryRoot $relative
        if ([IO.File]::Exists($path)) {
            "$((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash)  $relative"
        }
    }
    $bytes = [Text.Encoding]::UTF8.GetBytes($manifest -join [char]10)
    $digest = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes))
    $changes = git -C $repositoryRoot status --porcelain --untracked-files=normal -- @inputs
    if ($LASTEXITCODE -ne 0) {
        throw "Cannot check the candidate working tree."
    }
    $state = if ($changes) { "local changes to build inputs" } else { "clean build inputs" }
    return "HEAD $head ($state), input SHA-256 $digest"
}

function Compress-PackageForSizeBudget {
    param([Parameter(Mandatory = $true)][string]$Path)

    $fullPath = Assert-RepositoryPath $Path
    $temporaryPath = "$fullPath.smallest"
    if (Test-Path -LiteralPath $temporaryPath) {
        Remove-Item -LiteralPath $temporaryPath -Force
    }

    $inputStream = $null
    $outputStream = $null
    $source = $null
    $destination = $null
    $completed = $false
    try {
        $inputStream = [IO.File]::OpenRead($fullPath)
        $outputStream = [IO.File]::Create($temporaryPath)
        $source = [IO.Compression.ZipArchive]::new(
            $inputStream,
            [IO.Compression.ZipArchiveMode]::Read,
            $true)
        $destination = [IO.Compression.ZipArchive]::new(
            $outputStream,
            [IO.Compression.ZipArchiveMode]::Create,
            $true)
        foreach ($entry in $source.Entries) {
            $compressedEntry = $destination.CreateEntry(
                $entry.FullName,
                [IO.Compression.CompressionLevel]::SmallestSize)
            $compressedEntry.LastWriteTime = $entry.LastWriteTime
            $compressedEntry.ExternalAttributes = $entry.ExternalAttributes
            $sourceEntryStream = $entry.Open()
            $destinationEntryStream = $compressedEntry.Open()
            try {
                $sourceEntryStream.CopyTo($destinationEntryStream)
            }
            finally {
                $destinationEntryStream.Dispose()
                $sourceEntryStream.Dispose()
            }
        }
        $destination.Dispose()
        $destination = $null
        $source.Dispose()
        $source = $null
        $completed = $true
    }
    finally {
        if ($null -ne $destination) { $destination.Dispose() }
        if ($null -ne $source) { $source.Dispose() }
        if ($null -ne $outputStream) { $outputStream.Dispose() }
        if ($null -ne $inputStream) { $inputStream.Dispose() }
        if (-not $completed -and (Test-Path -LiteralPath $temporaryPath)) {
            Remove-Item -LiteralPath $temporaryPath -Force
        }
    }

    Move-Item -LiteralPath $temporaryPath -Destination $fullPath -Force
}

function Invoke-DotNet {
    param(
        [Parameter(Mandatory = $true)][string[]]$Arguments,
        [switch]$RejectIlWarnings
    )

    Write-Host "dotnet $($Arguments -join ' ')"
    $output = [System.Collections.Generic.List[string]]::new()
    & dotnet @Arguments 2>&1 | ForEach-Object {
        $line = $_.ToString()
        $output.Add($line)
        Write-Host $line
    }
    $exitCode = $LASTEXITCODE
    $text = $output -join [Environment]::NewLine

    if ($exitCode -ne 0) {
        throw "dotnet command failed with exit code $exitCode."
    }

    if ($RejectIlWarnings -and $text -match '\b(?:IL2\d{3}|IL3050)\b') {
        throw "The command emitted a prohibited trim or AOT warning."
    }

}

function Assert-FileSizeBudget {
    param(
        [Parameter(Mandatory = $true)][string]$Path,
        [Parameter(Mandatory = $true)][long]$MaximumBytes,
        [Parameter(Mandatory = $true)][string]$Description
    )

    $file = Get-Item -LiteralPath $Path
    if ($file.Length -gt $MaximumBytes) {
        throw "$Description is $($file.Length) bytes; the release budget is $MaximumBytes bytes (over by $($file.Length - $MaximumBytes) bytes)."
    }

    return $file.Length
}

function Assert-DirectorySizeBudget {
    param(
        [Parameter(Mandatory = $true)][string]$Path,
        [Parameter(Mandatory = $true)][long]$MaximumBytes,
        [Parameter(Mandatory = $true)][string]$Description
    )

    $measurement = Get-ChildItem -LiteralPath $Path -Recurse -File | Measure-Object -Property Length -Sum
    $actualBytes = if ($null -eq $measurement.Sum) { 0L } else { [long]$measurement.Sum }
    if ($actualBytes -gt $MaximumBytes) {
        throw "$Description is $actualBytes bytes; the release budget is $MaximumBytes bytes (over by $($actualBytes - $MaximumBytes) bytes)."
    }

    return $actualBytes
}

function Write-CompletedProcessLines {
    param(
        [Parameter(Mandatory = $true)][IO.StreamReader]$Reader,
        [Parameter(Mandatory = $true)][IO.StreamWriter]$Writer,
        [Parameter(Mandatory = $true)][ref]$ReadTask,
        [Parameter(Mandatory = $true)][ref]$ReadCompleted,
        [ValidateRange(1, 4096)][int]$MaxLines = 256
    )

    $linesWritten = 0
    while (-not $ReadCompleted.Value `
        -and $ReadTask.Value.IsCompleted `
        -and $linesWritten -lt $MaxLines) {
        $line = $ReadTask.Value.GetAwaiter().GetResult()
        if ($null -eq $line) {
            $ReadCompleted.Value = $true
            break
        }

        $Writer.WriteLine($line)
        $Writer.Flush()
        Write-Host $line
        $ReadTask.Value = $Reader.ReadLineAsync()
        $linesWritten++
    }
}

function Invoke-DotNetWithTimeout {
    param(
        [Parameter(Mandatory = $true)][string[]]$Arguments,
        [Parameter(Mandatory = $true)][TimeSpan]$Timeout,
        [Parameter(Mandatory = $true)][string]$StdoutPath,
        [Parameter(Mandatory = $true)][string]$StderrPath
    )

    $startInfo = [Diagnostics.ProcessStartInfo]::new()
    $startInfo.FileName = "dotnet"
    $startInfo.UseShellExecute = $false
    # Long-lived MSBuild nodes must not retain these redirected test pipes.
    $startInfo.Environment["MSBUILDDISABLENODEREUSE"] = "1"
    $startInfo.RedirectStandardOutput = $true
    $startInfo.RedirectStandardError = $true
    foreach ($argument in $Arguments) {
        $startInfo.ArgumentList.Add($argument)
    }

    $process = [Diagnostics.Process]::new()
    $process.StartInfo = $startInfo
    $utf8WithoutBom = [Text.UTF8Encoding]::new($false)
    $stdoutWriter = [IO.StreamWriter]::new($StdoutPath, $false, $utf8WithoutBom)
    $stderrWriter = [IO.StreamWriter]::new($StderrPath, $false, $utf8WithoutBom)
    $processStarted = $false

    try {
        Write-Host "dotnet $($Arguments -join ' ')"
        $processStarted = $process.Start()
        if (-not $processStarted) {
            throw "The dotnet process could not be started."
        }

        $stdoutTask = $process.StandardOutput.ReadLineAsync()
        $stderrTask = $process.StandardError.ReadLineAsync()
        $stdoutCompleted = $false
        $stderrCompleted = $false
        $deadline = [DateTimeOffset]::UtcNow.Add($Timeout)

        while (-not $process.HasExited) {
            Write-CompletedProcessLines `
                $process.StandardOutput $stdoutWriter ([ref]$stdoutTask) ([ref]$stdoutCompleted)
            Write-CompletedProcessLines `
                $process.StandardError $stderrWriter ([ref]$stderrTask) ([ref]$stderrCompleted)

            if ([DateTimeOffset]::UtcNow -ge $deadline) {
                throw "dotnet command exceeded $($Timeout.TotalMinutes) minutes. See $StdoutPath and $StderrPath."
            }

            Start-Sleep -Milliseconds 100
        }

        $drainDeadline = [DateTimeOffset]::UtcNow.AddSeconds(2)
        while ((-not $stdoutCompleted -or -not $stderrCompleted) `
            -and [DateTimeOffset]::UtcNow -lt $drainDeadline) {
            Write-CompletedProcessLines `
                $process.StandardOutput $stdoutWriter ([ref]$stdoutTask) ([ref]$stdoutCompleted)
            Write-CompletedProcessLines `
                $process.StandardError $stderrWriter ([ref]$stderrTask) ([ref]$stderrCompleted)
            if (-not $stdoutCompleted -or -not $stderrCompleted) {
                Start-Sleep -Milliseconds 25
            }
        }

        if ($process.ExitCode -ne 0) {
            throw "dotnet command failed with exit code $($process.ExitCode). See $StdoutPath and $StderrPath."
        }
        if (-not $stdoutCompleted -or -not $stderrCompleted) {
            throw "dotnet exited successfully, but a descendant kept its redirected output open. See $StdoutPath and $StderrPath."
        }
    }
    finally {
        if ($processStarted -and -not $process.HasExited) {
            try {
                $process.Kill($true)
                if (-not $process.WaitForExit(10000)) {
                    Write-Warning "The dotnet process tree did not exit within 10 seconds after it was killed."
                }
            }
            catch {
                Write-Warning "Could not stop the dotnet process tree: $($_.Exception.Message)"
            }
        }

        try {
            $stdoutWriter.Flush()
            $stderrWriter.Flush()
        }
        catch {
            Write-Warning "Could not flush the dotnet process logs: $($_.Exception.Message)"
        }

        foreach ($writer in @($stdoutWriter, $stderrWriter)) {
            try {
                $writer.Dispose()
            }
            catch {
                Write-Warning "Could not close a dotnet process log: $($_.Exception.Message)"
            }
        }

        try {
            $process.Dispose()
        }
        catch {
            Write-Warning "Could not dispose the dotnet process handle: $($_.Exception.Message)"
        }
    }
}

function Get-ZipEntries {
    param([Parameter(Mandatory = $true)][string]$Path)

    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $archive = [IO.Compression.ZipFile]::OpenRead($Path)
    try {
        return @($archive.Entries | ForEach-Object FullName)
    }
    finally {
        $archive.Dispose()
    }
}

function Read-ZipEntry {
    param(
        [Parameter(Mandatory = $true)][string]$Path,
        [Parameter(Mandatory = $true)][string]$EntryName
    )

    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $archive = [IO.Compression.ZipFile]::OpenRead($Path)
    try {
        $entry = $archive.GetEntry($EntryName)
        if ($null -eq $entry) {
            throw "Package entry '$EntryName' was not found."
        }

        $reader = [IO.StreamReader]::new($entry.Open())
        try {
            return $reader.ReadToEnd()
        }
        finally {
            $reader.Dispose()
        }
    }
    finally {
        $archive.Dispose()
    }
}

function Assert-PackageContents {
    param(
        [Parameter(Mandatory = $true)][string]$PackagePath,
        [Parameter(Mandatory = $true)][string]$SymbolPackagePath,
        [Parameter(Mandatory = $true)][string]$ExpectedVersion
    )

    $entries = Get-ZipEntries $PackagePath
    Assert-ComponentAssets $packageProject $entries
    $requiredEntries = @(
        "README.md",
        "LICENSE",
        "lib/net10.0/Bzs.Blazor.dll",
        "lib/net10.0/Bzs.Blazor.xml",
        "lib/net10.0/zh-Hans/Bzs.Blazor.resources.dll",
        "staticwebassets/bzs.blazor.css",
        "staticwebassets/bzs.focus.js",
        "staticwebassets/Components/Form/BzsCheckbox.razor.js",
        "staticwebassets/Components/DataGrid/BzsDataGrid.razor.js",
        "staticwebassets/Components/Optics/BzsOpticalBackground.razor.js",
        "staticwebassets/Components/Surface/BzsSurface.razor.js",
        "staticwebassets/Components/Dialog/BzsDialog.razor.js",
        "staticwebassets/Components/Form/BzsAutocomplete.razor.js",
        "staticwebassets/Components/Form/BzsDateInput.razor.js",
        "staticwebassets/Components/Form/BzsFileUpload.razor.js",
        "staticwebassets/Components/Form/BzsDropZone.razor.js",
        "staticwebassets/Components/Form/BzsSelect.razor.js",
        "staticwebassets/Components/Popover/BzsPopover.razor.js",
        "staticwebassets/Components/Tabs/BzsTabs.razor.js",
        "staticwebassets/Components/Theme/BzsThemeProvider.razor.js",
        "build/Bzs.Blazor.props",
        "buildTransitive/Bzs.Blazor.props"
    )
    foreach ($entry in $requiredEntries) {
        if ($entries -notcontains $entry) {
            throw "Package is missing required entry '$entry'."
        }
    }

    $licenseText = Read-ZipEntry $PackagePath "LICENSE"
    $repositoryLicenseText = Get-Content -Raw -LiteralPath (Join-Path $repositoryRoot "LICENSE")
    if (-not [string]::Equals($licenseText, $repositoryLicenseText, [StringComparison]::Ordinal)) {
        throw "Package LICENSE does not match the repository LICENSE."
    }

    $requiredLicenseText = [ordered]@{
        "Copyright (c) 2026 tongyu" = 1
        "Permission is hereby granted, free of charge, to any person obtaining a copy" = 2
        "The above copyright notice and this permission notice shall be included in all" = 2
        'THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR' = 2
        "ISC License" = 1
        "Copyright (c) 2026 Lucide Icons and Contributors" = 1
        "Permission to use, copy, modify, and/or distribute this software for any" = 1
        "copyright notice and this permission notice appear in all copies." = 1
        'THE SOFTWARE IS PROVIDED "AS IS" AND THE AUTHOR DISCLAIMS ALL WARRANTIES WITH' = 1
        "The MIT License (MIT) (for the icons listed above)" = 1
        "Copyright (c) 2013-present Cole Bemis" = 1
        "Source: https://github.com/lucide-icons/lucide" = 1
    }
    foreach ($notice in $requiredLicenseText.GetEnumerator()) {
        $occurrenceCount = [regex]::Matches(
            $licenseText,
            [regex]::Escape($notice.Key)).Count
        if ($occurrenceCount -ne $notice.Value) {
            throw "Package LICENSE must contain '$($notice.Key)' exactly $($notice.Value) time(s); found $occurrenceCount."
        }
    }

    if (-not ($entries | Where-Object { $_ -match '^staticwebassets/Bzs\.Blazor\..+\.bundle\.scp\.css$' })) {
        throw "Package is missing the scoped CSS bundle."
    }

    $symbolEntries = Get-ZipEntries $SymbolPackagePath
    if ($symbolEntries -notcontains "lib/net10.0/Bzs.Blazor.pdb") {
        throw "Symbol package is missing lib/net10.0/Bzs.Blazor.pdb."
    }

    [xml]$nuspec = Read-ZipEntry $PackagePath "Bzs.Blazor.nuspec"
    $metadata = $nuspec.package.metadata
    if ($metadata.id -ne "Bzs.Blazor" -or $metadata.version -ne $ExpectedVersion) {
        throw "Package identity or version is incorrect; expected Bzs.Blazor $ExpectedVersion."
    }
    if ($metadata.license.type -ne "expression" -or $metadata.license.'#text' -ne "MIT") {
        throw "Package license metadata is incorrect."
    }
    if ($metadata.readme -ne "README.md") {
        throw "Package README metadata is missing."
    }

    $dependencyIds = @($metadata.dependencies.group.dependency | ForEach-Object id)
    $unexpectedDependencies = $dependencyIds | Where-Object {
        $_ -notin @("Microsoft.AspNetCore.Components.Web", "Microsoft.Extensions.Localization")
    }
    if ($unexpectedDependencies) {
        throw "Package has unexpected runtime dependencies: $($unexpectedDependencies -join ', ')"
    }
}

function Assert-EffectsPackageContents {
    param(
        [Parameter(Mandatory = $true)][string]$PackagePath,
        [Parameter(Mandatory = $true)][string]$SymbolPackagePath,
        [Parameter(Mandatory = $true)][string]$ExpectedVersion
    )

    $entries = Get-ZipEntries $PackagePath
    Assert-ComponentAssets $effectsProject $entries -IncludeStyles
    foreach ($entry in @(
        "README.md", "LICENSE",
        "lib/net10.0/Bzs.Blazor.Effects.dll", "lib/net10.0/Bzs.Blazor.Effects.xml",
        "lib/net10.0/zh-Hans/Bzs.Blazor.Effects.resources.dll",
        "staticwebassets/Components/Composition/BzsEffect.razor.js",
        "staticwebassets/Components/Graphics/BzsShaderSurface.razor.js",
        "staticwebassets/Components/Gallery/BzsGallery.razor.css",
        "staticwebassets/Components/Navigation/BzsEffectDock.razor.css",
        "staticwebassets/Components/Navigation/BzsFluidMenu.razor.css",
        "staticwebassets/Components/Navigation/BzsPillNavigation.razor.css",
        "staticwebassets/Components/Transitions/BzsPageTransition.razor.css",
        "staticwebassets/halo.css", "staticwebassets/Components/Halo/BzsHalo.razor.js",
        "build/Bzs.Blazor.Effects.props", "buildTransitive/Bzs.Blazor.Effects.props")) {
        if ($entries -notcontains $entry) {
            throw "Effects package is missing required entry '$entry'."
        }
    }

    if ($entries -match '\.bundle\.scp\.css$') {
        throw "The Effects package must not import its optional styles at application startup."
    }
    if ((Read-ZipEntry $PackagePath "LICENSE") -cne (Get-Content -Raw -LiteralPath (Join-Path $repositoryRoot "LICENSE"))) {
        throw "The Effects package LICENSE does not match the repository LICENSE."
    }
    if ((Get-ZipEntries $SymbolPackagePath) -notcontains "lib/net10.0/Bzs.Blazor.Effects.pdb") {
        throw "Effects symbol package is missing lib/net10.0/Bzs.Blazor.Effects.pdb."
    }

    [xml]$nuspec = Read-ZipEntry $PackagePath "Bzs.Blazor.Effects.nuspec"
    $metadata = $nuspec.package.metadata
    if ($metadata.id -ne "Bzs.Blazor.Effects" -or $metadata.version -ne $ExpectedVersion) {
        throw "Expected Bzs.Blazor.Effects $ExpectedVersion."
    }

    $dependencies = @($metadata.SelectNodes(
        "*[local-name()='dependencies']/*[local-name()='group']/*[local-name()='dependency']"))
    if ($dependencies.Count -ne 1 -or $dependencies[0].id -ne "Bzs.Blazor" -or
        $dependencies[0].version -ne $ExpectedVersion -or $entries -contains "lib/net10.0/Bzs.Blazor.dll") {
        throw "Effects must depend on Bzs.Blazor $ExpectedVersion through NuGet."
    }
}

function Assert-RestoredPackageMatches {
    param(
        [Parameter(Mandatory = $true)][string]$ExpectedPackagePath,
        [Parameter(Mandatory = $true)][string]$ExpectedVersion,
        [string]$PackageId = "Bzs.Blazor"
    )

    $packageFolder = $PackageId.ToLowerInvariant()
    $restoredPackagePath = Join-NativePath $consumerPackagesDirectory @(
        $packageFolder,
        $ExpectedVersion,
        "$packageFolder.$ExpectedVersion.nupkg")
    if (-not (Test-Path -LiteralPath $restoredPackagePath)) {
        throw "The isolated consumer cache does not contain $PackageId $ExpectedVersion."
    }

    $expectedHash = (Get-FileHash -LiteralPath $ExpectedPackagePath -Algorithm SHA256).Hash
    $restoredHash = (Get-FileHash -LiteralPath $restoredPackagePath -Algorithm SHA256).Hash
    if ($expectedHash -ne $restoredHash) {
        throw "The temporary consumer restored a different $PackageId $ExpectedVersion package."
    }
}

function Copy-ConsumerTemplate {
    param([Parameter(Mandatory = $true)][string]$Destination)
    Get-ChildItem -LiteralPath $consumerTemplate | Copy-Item -Destination $Destination -Recurse -Force
    # Copy source only. The consuming project never references the Catalog assembly.
    $workbench = Join-NativePath $repositoryRoot @(
        "site", "Bzs.Blazor.Site.Catalog", "Components", "OpticalEdit")
    $shared = Join-NativePath $Destination @("Bzs.Blazor.Consumer", "Components", "OpticalEdit")
    New-Item -ItemType Directory -Path $shared -Force | Out-Null
    Get-ChildItem -LiteralPath $workbench -File | Copy-Item -Destination $shared -Force
}

function Add-EffectsConsumerOverlay {
    param([Parameter(Mandatory = $true)][string[]]$ProjectPaths)

    Get-ChildItem -LiteralPath $effectsConsumerOverlay | Copy-Item -Destination $effectsConsumerRoot -Recurse -Force

    foreach ($projectPath in $ProjectPaths) {
        [xml]$projectXml = Get-Content -Raw -LiteralPath $projectPath
        $coreReference = $projectXml.SelectSingleNode("/Project/ItemGroup/PackageReference[@Include='Bzs.Blazor']")
        $effectsReference = $projectXml.CreateElement("PackageReference")
        $effectsReference.SetAttribute("Include", "Bzs.Blazor.Effects")
        $effectsReference.SetAttribute("Version", $coreReference.GetAttribute("Version"))
        $coreReference.ParentNode.InsertAfter($effectsReference, $coreReference) | Out-Null
        $projectXml.Save($projectPath)
    }
}

function Assert-ConsumerRuntimePackages {
    param(
        [Parameter(Mandatory = $true)][string]$HostProject,
        [switch]$WithEffects
    )

    $assetsPath = Join-NativePath (Split-Path -Parent $HostProject) @("obj", "project.assets.json")
    $libraries = (Get-Content -Raw -LiteralPath $assetsPath | ConvertFrom-Json -AsHashtable).libraries
    $core = $libraries["Bzs.Blazor/$Version"]
    if (($libraries.Keys -like "Bzs.Blazor.Site*/*") -or ($libraries.Keys -like "Bzs.Blazor.Demo*/*")) {
        throw "The package consumer cannot depend on the site catalog."
    }
    if ($null -eq $core -or $core.type -ne "package") {
        throw "The consumer must restore Bzs.Blazor $Version as a NuGet package."
    }
    if ($WithEffects) {
        $effects = $libraries["Bzs.Blazor.Effects/$Version"]
        if ($null -eq $effects -or $effects.type -ne "package") {
            throw "The combined consumer must restore Bzs.Blazor.Effects $Version as a NuGet package."
        }
    }
    elseif ($libraries.Keys -like "Bzs.Blazor.Effects/*") {
        throw "The core-only consumer unexpectedly restored Bzs.Blazor.Effects."
    }
}

function Set-ConsumerPackageVersion {
    param(
        [Parameter(Mandatory = $true)][string[]]$ProjectPaths,
        [Parameter(Mandatory = $true)][string]$PackageVersion
    )

    foreach ($projectPath in $ProjectPaths) {
        [xml]$projectXml = Get-Content -Raw -LiteralPath $projectPath
        $packageReferences = @($projectXml.SelectNodes(
            "/Project/ItemGroup/PackageReference[@Include='Bzs.Blazor']"))
        if ($packageReferences.Count -ne 1) {
            throw "Consumer project '$projectPath' must contain exactly one Bzs.Blazor package reference."
        }

        $packageReferences[0].SetAttribute("Version", $PackageVersion)
        $projectXml.Save($projectPath)
    }
}

function Get-OpenPort {
    $listener = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, 0)
    $listener.Start()
    try {
        return ([Net.IPEndPoint]$listener.LocalEndpoint).Port
    }
    finally {
        $listener.Stop()
    }
}

function Invoke-PackageTests {
    param([string]$LogName, [string]$TestProject, [string]$TestFilter, [System.Collections.IDictionary]$TestEnvironment)

    $previousTestEnvironment = @{}
    try {
        foreach ($entry in $TestEnvironment.GetEnumerator()) {
            $previousTestEnvironment[$entry.Key] = [Environment]::GetEnvironmentVariable($entry.Key)
            [Environment]::SetEnvironmentVariable($entry.Key, ($entry.Value ?? [NullString]::Value))
        }

        $consumerTestResults = Join-Path $releaseRoot "package-consumer-tests"
        New-Item -ItemType Directory -Path $consumerTestResults -Force | Out-Null
        $testArguments = @(
            "test", $TestProject,
            "--configuration", $Configuration,
            "--no-build", "--no-restore",
            "--results-directory", $consumerTestResults,
            "--logger", "trx;LogFileName=$LogName.trx",
            "--blame-hang",
            "--blame-hang-timeout", "3m",
            "--blame-hang-dump-type", "none")
        if ($TestFilter) {
            $testArguments += @("--filter", $TestFilter)
        }

        Invoke-DotNetWithTimeout -Arguments $testArguments `
            -Timeout ([TimeSpan]::FromMinutes(5)) `
            -StdoutPath (Join-Path $consumerTestResults "$LogName.test.stdout.log") `
            -StderrPath (Join-Path $consumerTestResults "$LogName.test.stderr.log")

        $path = Join-Path $consumerTestResults "$LogName.trx"
        $verificationResults.Add((Get-PackageTestEvidence $LogName $path))
    }
    finally {
        foreach ($entry in $TestEnvironment.GetEnumerator()) {
            [Environment]::SetEnvironmentVariable(
                $entry.Key,
                ($previousTestEnvironment[$entry.Key] ?? [NullString]::Value))
        }
    }
}

function Assert-CombinedAssetIntegrity {
    param([string]$Manifest, [string]$Stage)

    foreach ($id in "core", "effects") {
        $path = if ($id -eq "core") { $packagePath } else { $effectsPackagePath }
        Invoke-PackageTests "integrity-$Stage-$id" $consumerTestProject `
            "FullyQualifiedName~PublishedPackageStaticAssetsMatchEndpointIntegrityMetadata" @{
                BZS_PACKAGE_PATH = $path
                BZS_PACKAGE_STATIC_WEB_ASSETS_MANIFEST = $Manifest
            }
    }
}

function Invoke-PackageConsumerSmoke {
    param(
        [Parameter(Mandatory = $true)][string[]]$ProcessArguments,
        [Parameter(Mandatory = $true)][string]$WorkingDirectory,
        [Parameter(Mandatory = $true)][string]$Runtimes,
        [Parameter(Mandatory = $true)][string]$LogName,
        [Parameter(Mandatory = $true)][string]$AspNetCoreEnvironment,
        [Parameter(Mandatory = $true)][string]$PackagePath,
        [Parameter(Mandatory = $true)][string]$StaticWebAssetsManifestPath,
        [string]$TestProject = $consumerTestProject,
        [string]$TestFilter,
        [ValidateSet("core", "combined")][string]$EffectsCombination
    )

    $port = Get-OpenPort
    $baseUrl = "http://127.0.0.1:$port"
    $stdoutPath = Join-Path $releaseRoot "$LogName.stdout.log"
    $stderrPath = Join-Path $releaseRoot "$LogName.stderr.log"
    $arguments = @($ProcessArguments) + @("--urls", $baseUrl)

    $previousAspNetCoreEnvironment = $env:ASPNETCORE_ENVIRONMENT
    try {
        $env:ASPNETCORE_ENVIRONMENT = $AspNetCoreEnvironment
        $startProcessParameters = @{
            FilePath = "dotnet"
            ArgumentList = $arguments
            WorkingDirectory = $WorkingDirectory
            RedirectStandardOutput = $stdoutPath
            RedirectStandardError = $stderrPath
            PassThru = $true
        }
        if ($IsWindows) {
            $startProcessParameters["WindowStyle"] = "Hidden"
        }

        $consumerProcess = Start-Process @startProcessParameters
    }
    finally {
        if ($null -eq $previousAspNetCoreEnvironment) {
            Remove-Item Env:ASPNETCORE_ENVIRONMENT -ErrorAction SilentlyContinue
        }
        else {
            $env:ASPNETCORE_ENVIRONMENT = $previousAspNetCoreEnvironment
        }
    }

    $smokeFailure = $null
    try {
        $deadline = [DateTimeOffset]::UtcNow.AddSeconds(90)
        do {
            if ($consumerProcess.HasExited) {
                throw "The package consumer exited with code $($consumerProcess.ExitCode). See $stderrPath."
            }

            try {
                $response = Invoke-WebRequest -Uri $baseUrl -UseBasicParsing -TimeoutSec 2
                if ($response.StatusCode -eq 200) {
                    break
                }
            }
            catch {
            }

            Start-Sleep -Milliseconds 250
        } while ([DateTimeOffset]::UtcNow -lt $deadline)

        if ([DateTimeOffset]::UtcNow -ge $deadline) {
            throw "The package consumer did not become ready at $baseUrl."
        }

        $testEnvironment = [ordered]@{
            BROWSER = $null
            BZS_UPGRADE_STAGE = $null
            BZS_DEMO_BASE_URL = $null
            BZS_PACKAGE_CONSUMER_BASE_URL = $baseUrl
            BZS_PACKAGE_CONSUMER_RUNTIMES = $Runtimes
            BZS_PACKAGE_PATH = $PackagePath
            BZS_PACKAGE_STATIC_WEB_ASSETS_MANIFEST = $StaticWebAssetsManifestPath
            BZS_EFFECTS_PACKAGE_COMBINATION = $EffectsCombination
        }
        Invoke-PackageTests $LogName $TestProject $TestFilter $testEnvironment
    }
    catch {
        $smokeFailure = $_
        throw
    }
    finally {
        $cleanupFailure = $null
        if (-not $consumerProcess.HasExited) {
            try {
                $consumerProcess.Kill($true)
                if (-not $consumerProcess.WaitForExit(10000)) {
                    $cleanupFailure = "The package consumer process tree did not exit within 10 seconds after it was killed."
                }
            }
            catch {
                $cleanupFailure = "Could not stop the package consumer process tree: $($_.Exception.Message)"
            }
        }

        try {
            $consumerProcess.Dispose()
        }
        catch {
            if ($null -eq $cleanupFailure) {
                $cleanupFailure = "Could not dispose the package consumer process handle: $($_.Exception.Message)"
            }
        }

        if ($null -ne $cleanupFailure) {
            if ($null -eq $smokeFailure) {
                throw $cleanupFailure
            }

            Write-Warning "$cleanupFailure The earlier package smoke failure remains primary."
        }
    }
}

function Publish-PackageConsumer {
    param(
        [Parameter(Mandatory = $true)][string]$Root,
        [Parameter(Mandatory = $true)][string]$HostProject,
        [Parameter(Mandatory = $true)][string]$StandaloneProject,
        [Parameter(Mandatory = $true)][ValidateSet("core", "combined")][string]$Combination
    )

    $withEffects = $Combination -eq "combined"
    $suffix = if ($withEffects) { "-effects" } else { "" }
    $destination = Reset-Directory "$publishDirectory$suffix"
    Invoke-DotNet @(
        "publish", $HostProject, "--configuration", $Configuration,
        "--no-restore", "--output", $destination) -RejectIlWarnings

    $manifest = Join-NativePath $Root @(
        "Bzs.Blazor.Consumer", "obj", $Configuration, "net10.0", "staticwebassets.publish.endpoints.json")
    if (-not (Test-Path -LiteralPath $manifest -PathType Leaf)) {
        throw "The published $Combination consumer did not generate a static web asset endpoint manifest."
    }

    if ($withEffects) {
        Assert-CombinedAssetIntegrity $manifest "publish"
    }

    # Set the base in the disposable source before compression and fingerprinting.
    # Both publishes must exercise exactly the same app and package cache.
    $indexPath = Join-NativePath (Split-Path -Parent $StandaloneProject) @("wwwroot", "index.html")
    $template = Get-Content -LiteralPath $indexPath -Raw
    if (-not $template.Contains('<base href="/aot/"')) {
        throw "The standalone consumer must have a replaceable /aot/ base."
    }

    foreach ($runtime in @("trimmed", "aot")) {
        $aot = $runtime -eq "aot"
        $output = Reset-Directory (Join-Path $releaseRoot "$runtime-client$suffix")
        $index = $template.Replace('<base href="/aot/"', ('<base href="/' + $runtime + '/"'))
        [IO.File]::WriteAllText($indexPath, $index)
        $options = @("-p:RunAOTCompilation=$($aot.ToString().ToLowerInvariant())", "-p:PublishTrimmed=true")
        Invoke-DotNet (@("restore", $StandaloneProject) + $options + $restoreSources)
        Assert-ConsumerRuntimePackages -HostProject $StandaloneProject -WithEffects:$withEffects
        Assert-RestoredPackageMatches $packagePath $Version
        if ($withEffects) {
            Assert-RestoredPackageMatches $effectsPackagePath $Version -PackageId "Bzs.Blazor.Effects"
        }
        Invoke-DotNet (@(
            "publish", $StandaloneProject, "--configuration", $Configuration,
            "--no-restore", "--output", $output) + $options) -RejectIlWarnings

        $webRoot = Join-Path $output "wwwroot"
        $publishedRoot = Join-NativePath $destination @("wwwroot", $runtime)
        New-Item -ItemType Directory -Path $publishedRoot -Force | Out-Null
        Get-ChildItem -LiteralPath $webRoot | Copy-Item -Destination $publishedRoot -Recurse -Force
        $frameworkRoot = Join-Path $publishedRoot "_framework"
        if (-not (Get-ChildItem -LiteralPath $frameworkRoot -Filter "*.dat")) {
            throw "The $Combination $runtime consumer is missing ICU globalization data."
        }
        $resources = Join-Path $frameworkRoot "zh-Hans"
        if (-not (Get-ChildItem -LiteralPath $resources -Filter "Bzs.Blazor.resources*.wasm")) {
            throw "The $Combination $runtime consumer is missing the zh-Hans package satellite resource."
        }
        $frameworkSizes["$Combination $runtime"] = Assert-DirectorySizeBudget `
            -Path $frameworkRoot -MaximumBytes $aotFrameworkSizeBudgetBytes `
            -Description "Published $Combination $runtime _framework directory"
    }

    $smoke = @{
        ProcessArguments = @("Bzs.Blazor.Consumer.dll")
        WorkingDirectory = $destination
        AspNetCoreEnvironment = "Production"
        PackagePath = $packagePath
        StaticWebAssetsManifestPath = $manifest
    }
    if (-not $withEffects) {
        Invoke-PackageConsumerSmoke @smoke -Runtimes "server,aot" -LogName "consumer-published"
    }
    Invoke-PackageConsumerSmoke @smoke -Runtimes "server,trimmed,aot" `
        -LogName "consumer-published-navigation$suffix" `
        -TestProject $browserTestProject -TestFilter "FullyQualifiedName~PublishedPackageTests" `
        -EffectsCombination $Combination
}

& (Join-Path $repositoryRoot "tests" "ReleaseEvidence.Tests.ps1")
$verificationResults = [Collections.Generic.List[string]]::new()
$collectGraphics = $MeasureGraphics -or $env:BZS_GRAPHICS_COST -eq "1"
$candidate = Get-CandidateIdentity
Write-Host "Release candidate: $candidate"
Reset-Directory $releaseRoot | Out-Null
New-Item -ItemType Directory -Path $packageDirectory | Out-Null

$buildPackages = $Stage -in "Full", "Pack"
if ($buildPackages) {
    Invoke-DotNet @("clean", $solutionPath, "--configuration", $Configuration)
    Invoke-DotNet @("restore", $solutionPath)
    Invoke-DotNet @("build", $solutionPath, "--configuration", $Configuration, "--no-restore") -RejectIlWarnings
    Invoke-LocalCandidateChecks {
        $solutionTests = Join-Path $releaseRoot "solution-tests"
        $testProject = if ($Stage -eq "Pack") { Join-Path $repositoryRoot "tests/Bzs.Blazor.Tests" } else { $solutionPath }
        $testArguments = @("test", $testProject, "--configuration", $Configuration, "--no-build", "--no-restore",
            "--results-directory", $solutionTests, "--logger", "trx")
        if ($SkipVisualRegression) {
            $testArguments += @("--filter", "FullyQualifiedName!~VisualRegressionTests")
        }
        Invoke-DotNet $testArguments
        $verificationResults.Add((Get-SolutionTestEvidence $solutionTests "Bzs.Blazor.Tests"))

        if ($Stage -eq "Pack") {
            $assembly = Join-Path (Split-Path $browserTestProject) "bin/$Configuration/net10.0/Bzs.Blazor.BrowserTests.dll"
            $discovered = & dotnet vstest $assembly --ListTests "--TestCaseFilter:FullyQualifiedName!~VisualRegressionTests"
            if ($LASTEXITCODE -ne 0) { throw "Browser test discovery failed." }
            $names = @($discovered | Where-Object { $_ -match '^    \S' } | ForEach-Object { $_.Trim() })
            if (!$names.Count) { throw "Browser discovery returned no tests." }
            $names | Set-Content -LiteralPath (Join-Path $releaseRoot "browser-tests.txt")
            return
        }

        $verificationResults.Add((Get-SolutionTestEvidence $solutionTests "Bzs.Blazor.BrowserTests"))
        if (!$SkipBrowserMatrix) {
            $browserMatrixScript = Join-NativePath $repositoryRoot @(
                "tests", "Bzs.Blazor.BrowserTests", "run-browser-matrix.ps1")
            $matrix = Join-Path $releaseRoot "browser-matrix"
            $targets = @("chromium", "mobile-chrome", "chrome", "msedge", "firefox", "webkit", "mobile-safari")
            & pwsh $browserMatrixScript -NoBuild -Configuration $Configuration -ArtifactsDirectory $matrix -Targets ($targets -join ",")
            if ($LASTEXITCODE -ne 0) {
                throw "The browser matrix failed."
            }
            foreach ($result in Get-MatrixTestEvidence $matrix $targets) {
                $verificationResults.Add($result)
            }
        }

        if ($collectGraphics) {
            $graphics = Join-Path $releaseRoot "graphics"
            $env:BZS_GRAPHICS_COST = "1"
            $env:BZS_GRAPHICS_COST_TRACE_DIR = Join-Path $graphics "traces"
            Invoke-DotNet @("test", $browserTestProject, "--configuration", $Configuration,
                "--no-build", "--no-restore", "--filter", "FullyQualifiedName~GraphicsCostTests",
                "--results-directory", $graphics, "--logger", "trx;LogFileName=graphics.trx")
            $required = @("MaterialLabMeasuresMovingAndSettledPointer",
                "ComparisonMatchesBrowserDrawCadenceAndReleasesGraphics",
                "OpticalBackgroundReusesEachSourceFrameAcrossTwoPanels")
            $verificationResults.Add("Graphics — $(Read-ReleaseTestEvidence (Join-Path $graphics 'graphics.trx') $required)")
        }
        else {
            $verificationResults.Add("Graphics — skipped. Use -MeasureGraphics to include the Chromium probe and traces.")
        }
    }

    Invoke-DotNet @(
        "pack", $packageProject,
        "--configuration", $Configuration,
        "--no-build", "--no-restore",
        "--output", $packageDirectory,
        "-p:Version=$Version")
    Invoke-DotNet @(
        "pack", $effectsProject,
        "--configuration", $Configuration,
        "--no-build", "--no-restore",
        "--output", $packageDirectory,
        "-p:Version=$Version")
}
else {
    # All consumers and the final gate use the bytes from the same Pack job.
    $inputPackages = Join-Path $ciChecks "check-pack/packages"
    Get-ChildItem -LiteralPath $inputPackages -File | Copy-Item -Destination $packageDirectory
}

$packagePath = Join-Path $packageDirectory "Bzs.Blazor.$Version.nupkg"
$symbolPackagePath = Join-Path $packageDirectory "Bzs.Blazor.$Version.snupkg"
$effectsPackagePath = Join-Path $packageDirectory "Bzs.Blazor.Effects.$Version.nupkg"
$effectsSymbolPackagePath = Join-Path $packageDirectory "Bzs.Blazor.Effects.$Version.snupkg"
if ($buildPackages) {
    Compress-PackageForSizeBudget $packagePath
    Compress-PackageForSizeBudget $effectsPackagePath
}
Assert-PackageContents $packagePath $symbolPackagePath $Version
Assert-EffectsPackageContents $effectsPackagePath $effectsSymbolPackagePath $Version
$packageSizeBytes = Assert-FileSizeBudget `
    -Path $packagePath `
    -MaximumBytes $packageSizeBudgetBytes `
    -Description "NuGet package"
$symbolPackageSizeBytes = Assert-FileSizeBudget `
    -Path $symbolPackagePath `
    -MaximumBytes $symbolPackageSizeBudgetBytes `
    -Description "NuGet symbol package"
$effectsSizeBytes = Assert-FileSizeBudget $effectsPackagePath $effectsSizeBudgetBytes "Effects NuGet package"
$effectsSymbolSizeBytes = Assert-FileSizeBudget $effectsSymbolPackagePath $effectsSymbolSizeBudgetBytes "Effects symbol package"
$frameworkSizes = [ordered]@{}

if ($Stage -in "Full", "Core", "Combined") {
    Reset-Directory $consumerPackagesDirectory | Out-Null
    $restoreSources = @(
        "-p:RestoreAdditionalProjectSources=$packageDirectory",
        "-p:RestorePackagesPath=$consumerPackagesDirectory")
    Invoke-DotNet @("restore", $consumerTestProject)
    Invoke-DotNet @("build", $consumerTestProject, "--configuration", $Configuration, "--no-restore")
}

if ($Stage -in "Full", "Core") {
    Reset-Directory $consumerRoot | Out-Null
    Copy-ConsumerTemplate -Destination $consumerRoot

    $hostProject = Join-NativePath $consumerRoot @("Bzs.Blazor.Consumer", "Bzs.Blazor.Consumer.csproj")
    $clientProject = Join-NativePath $consumerRoot @("Bzs.Blazor.Consumer.Client", "Bzs.Blazor.Consumer.Client.csproj")
    $aotProject = Join-NativePath $consumerRoot @("Bzs.Blazor.Consumer.Aot", "Bzs.Blazor.Consumer.Aot.csproj")
    Set-ConsumerPackageVersion @($hostProject, $clientProject, $aotProject) $Version
    Invoke-DotNet @("run", "--project", $exportProject, "--configuration", $Configuration, "--", $consumerRoot)
    $projectText = Get-Content -Raw $hostProject, $clientProject, $aotProject
    if ($projectText -match 'src[\\/]Bzs\.Blazor|Bzs\.Blazor\.csproj') {
        throw "The temporary consumer contains a forbidden runtime project reference."
    }

    Invoke-DotNet (@("restore", $hostProject) + $restoreSources)
    Assert-ConsumerRuntimePackages -HostProject $hostProject
    Assert-RestoredPackageMatches $packagePath $Version
    Invoke-DotNet @("build", $hostProject, "--configuration", $Configuration, "--no-restore", "-warnaserror:RZ10012")
    $staticWebAssetsManifestPath = Join-NativePath $consumerRoot @(
        "Bzs.Blazor.Consumer", "obj", $Configuration, "net10.0", "staticwebassets.build.endpoints.json")
    if (-not (Test-Path -LiteralPath $staticWebAssetsManifestPath -PathType Leaf)) {
        throw "The temporary consumer did not generate a static web asset endpoint manifest."
    }

    $coreConsumerSmoke = @{
        ProcessArguments = @(
            "run", "--project", $hostProject,
            "--configuration", $Configuration,
            "--no-build", "--no-restore", "--")
        WorkingDirectory = $consumerRoot
        Runtimes = "server,wasm,auto"
        AspNetCoreEnvironment = "Development"
        PackagePath = $packagePath
        StaticWebAssetsManifestPath = $staticWebAssetsManifestPath
    }
    Invoke-PackageConsumerSmoke @coreConsumerSmoke -LogName "consumer-source"

    Invoke-PackageConsumerSmoke @coreConsumerSmoke `
        -LogName "consumer-core-boundary" `
        -TestProject $browserTestProject `
        -TestFilter $effectsTestFilter `
        -EffectsCombination "core"
}

if ($Stage -in "Full", "Combined") {
    Reset-Directory $effectsConsumerRoot | Out-Null
    Copy-ConsumerTemplate -Destination $effectsConsumerRoot
    $effectsHostProject = Join-NativePath $effectsConsumerRoot @("Bzs.Blazor.Consumer", "Bzs.Blazor.Consumer.csproj")
    $effectsClientProject = Join-NativePath $effectsConsumerRoot @("Bzs.Blazor.Consumer.Client", "Bzs.Blazor.Consumer.Client.csproj")
    $effectsAotProject = Join-NativePath $effectsConsumerRoot @("Bzs.Blazor.Consumer.Aot", "Bzs.Blazor.Consumer.Aot.csproj")
    Set-ConsumerPackageVersion @($effectsHostProject, $effectsClientProject, $effectsAotProject) $Version
    Add-EffectsConsumerOverlay -ProjectPaths @($effectsClientProject, $effectsAotProject)
    Invoke-DotNet @("run", "--project", $exportProject, "--configuration", $Configuration, "--", $effectsConsumerRoot, "--effects")

    Invoke-DotNet (@("restore", $effectsHostProject) + $restoreSources)
    Assert-ConsumerRuntimePackages -HostProject $effectsHostProject -WithEffects
    Assert-RestoredPackageMatches $packagePath $Version
    Assert-RestoredPackageMatches $effectsPackagePath $Version -PackageId "Bzs.Blazor.Effects"
    Invoke-DotNet @("build", $effectsHostProject, "--configuration", $Configuration, "--no-restore", "-warnaserror:RZ10012")
    $effectsEndpointManifest = Join-NativePath $effectsConsumerRoot @(
        "Bzs.Blazor.Consumer", "obj", $Configuration, "net10.0", "staticwebassets.build.endpoints.json")
    if (-not (Test-Path -LiteralPath $effectsEndpointManifest -PathType Leaf)) {
        throw "The combined consumer did not generate a static web asset endpoint manifest."
    }

    Assert-CombinedAssetIntegrity $effectsEndpointManifest "build"
    Invoke-PackageConsumerSmoke `
        -ProcessArguments @(
            "run", "--project", $effectsHostProject,
            "--configuration", $Configuration,
            "--no-build", "--no-restore", "--") `
        -WorkingDirectory $effectsConsumerRoot `
        -Runtimes "server,wasm,auto" `
        -LogName "consumer-effects" `
        -AspNetCoreEnvironment "Development" `
        -PackagePath $effectsPackagePath `
        -StaticWebAssetsManifestPath $effectsEndpointManifest `
        -TestProject $browserTestProject `
        -TestFilter $effectsTestFilter `
        -EffectsCombination "combined"
}

if (!$SkipAot -and $Stage -in "Full", "Core", "Combined") {
    $workloadList = dotnet workload list | Out-String
    if ($workloadList -notmatch '(?m)^wasm-tools\s') {
        throw "The wasm-tools workload is required. Run 'dotnet workload install wasm-tools'."
    }
    if ($Stage -in "Full", "Core") {
        Publish-PackageConsumer $consumerRoot $hostProject $aotProject "core"
    }
    if ($Stage -in "Full", "Combined") {
        Publish-PackageConsumer $effectsConsumerRoot $effectsHostProject $effectsAotProject "combined"
    }
}

if ((Get-CandidateIdentity) -cne $candidate) {
    throw "The candidate changed during verification. Repeat the gate against one set of inputs."
}

if ($Stage -ne "Full") {
    $packages = @($packagePath, $symbolPackagePath, $effectsPackagePath, $effectsSymbolPackagePath)
    $hashes = @($packages | Get-FileHash -Algorithm SHA256 | Select-Object -ExpandProperty Hash)
    if ($Stage -ne "Collect") {
        $evidence = @{
            Stage = $Stage
            Candidate = $candidate
            Configuration = $Configuration
            Version = $Version
            Hashes = $hashes
            FrameworkSizes = $frameworkSizes
        }
        $evidence | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $releaseRoot "evidence.json")
        Write-Host "Completed the $Stage stage. The release gate requires all stages."
        return
    }

    foreach ($part in "pack", "core", "combined") {
        $directory = Join-Path $ciChecks "check-$part"
        $evidence = Get-Content -Raw -LiteralPath (Join-Path $directory "evidence.json") | ConvertFrom-Json -AsHashtable
        Assert-ReleaseStage $evidence $part $candidate $Configuration $Version $hashes $aotFrameworkSizeBudgetBytes
        if ($part -eq "pack") {
            $verificationResults.Add((Get-SolutionTestEvidence (Join-Path $directory "solution-tests") "Bzs.Blazor.Tests"))
            continue
        }
        foreach ($result in Get-ConsumerTestEvidence (Join-Path $directory "package-consumer-tests") $part) {
            $verificationResults.Add($result)
        }
        foreach ($size in $evidence.FrameworkSizes.GetEnumerator()) {
            $frameworkSizes.Add($size.Key, $size.Value)
        }
    }
    $discovered = @(Get-Content -LiteralPath (Join-Path $ciChecks "check-pack/browser-tests.txt"))
    $reported = [Collections.Generic.List[string]]::new()
    foreach ($shard in (Get-BrowserShardFilters).Keys) {
        $report = Join-Path $ciChecks "check-$shard/browser.trx"
        $counts = Read-ReleaseTestEvidence -Path $report -ExecutedNames $reported
        $verificationResults.Add("Browser $shard — $counts")
    }
    Assert-BrowserCoverage $discovered $reported.ToArray()
    $verificationResults.Add("Browser discovery — $($reported.Count) results match the complete non-visual suite.")
    $targets = @("chromium", "mobile-chrome", "chrome", "msedge", "firefox", "webkit", "mobile-safari")
    foreach ($result in Get-MatrixTestEvidence (Join-Path $ciChecks "check-matrix") $targets -RequirePlaywrightTargets) {
        $verificationResults.Add($result)
    }
    $verificationResults.Add("Graphics — skipped. Use -MeasureGraphics in a full local run.")
}

$remoteUrl = git -C $repositoryRoot remote get-url origin 2>$null
$sourceLinkStatus = if ($LASTEXITCODE -eq 0 -and -not [string]::IsNullOrWhiteSpace($remoteUrl)) {
    "An origin URL is configured. Source Link cannot resolve uncommitted changes at HEAD."
}
else {
    "No Git remote URL is configured; resolvable Source Link URLs cannot be produced."
}

@"
# Bzs.Blazor $Version $(if ($Stage -eq "Full") { "local" } else { "CI" }) verification

- Candidate: $candidate
- Configuration: $Configuration
- Solution test evidence: $(if ($Stage -eq "Full") { Join-Path $releaseRoot "solution-tests" } else { "check-pack and check-* browser artifacts in this workflow run" })
- Package: $packagePath
- Package size: $packageSizeBytes / $packageSizeBudgetBytes bytes
- Symbols: $symbolPackagePath
- Symbol package size: $symbolPackageSizeBytes / $symbolPackageSizeBudgetBytes bytes
- Symbols SHA-256: $((Get-FileHash -LiteralPath $symbolPackagePath -Algorithm SHA256).Hash)
- Package SHA-256: $((Get-FileHash -LiteralPath $packagePath -Algorithm SHA256).Hash)
- Effects package: $effectsPackagePath
- Effects package size: $effectsSizeBytes / $effectsSizeBudgetBytes bytes
- Effects SHA-256: $((Get-FileHash -LiteralPath $effectsPackagePath -Algorithm SHA256).Hash)
- Effects symbols: $effectsSymbolPackagePath
- Effects symbol size: $effectsSymbolSizeBytes / $effectsSymbolSizeBudgetBytes bytes
- Effects symbols SHA-256: $((Get-FileHash -LiteralPath $effectsSymbolPackagePath -Algorithm SHA256).Hash)
- Package-only consumer: $consumerRoot
- Core plus Effects consumer: $effectsConsumerRoot
- Isolated consumer packages: $consumerPackagesDirectory
- Published consumers: $(if ($SkipAot) { "skipped" } else { "$publishDirectory, $publishDirectory-effects" })
- Source Link: $sourceLinkStatus
- Visual regression skipped: $SkipVisualRegression
- Browser matrix skipped: $SkipBrowserMatrix
- WASM AOT publish skipped: $SkipAot
- Manual review and pinned Ubuntu CI approval are recorded separately.

## Test reports

Some tests require a specific package combination, published runtime or graphics profile. Check the corresponding run below for tests skipped in the general suite.

$(($verificationResults | ForEach-Object { "- $_" }) -join [Environment]::NewLine)

## WebAssembly payloads

$(foreach ($measurement in $frameworkSizes.GetEnumerator()) {
    "- $($measurement.Key) framework size: $($measurement.Value) / $aotFrameworkSizeBudgetBytes bytes$([Environment]::NewLine)"
})
"@ | Set-Content -Path $summaryPath -Encoding utf8

Write-Host "Release checks passed. Review the summary for skipped checks."
Write-Host "Package: $packagePath"
Write-Host "Summary: $summaryPath"
