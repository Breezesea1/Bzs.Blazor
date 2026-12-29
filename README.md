# Bzs.Blazor

Bzs.Blazor provides .NET 10 Razor components for Interactive Server, Interactive
WebAssembly, Interactive Auto and static server rendering. The core package owns
the controls, form integration, DataGrid, theme scopes and glass surfaces.
Bzs.Blazor.Effects adds optional animation and graphics. Neither package
references the demo applications or requires a client-side Node build.

**Preview 0.10.0-preview.1** introduces breaking changes since 0.7.0.
Start with the [bilingual upgrade guide](docs/migration/upgrade.md) for
appearance, persisted settings and the independent grid query, selection and
layout. The [preview notes](docs/releases/0.10.0-preview.1.md) describe the
release and verification scope.

## Install and register

Install the core preview from NuGet.org in each consuming host or client.

```sh
dotnet add package Bzs.Blazor --version 0.10.0-preview.1
```

For optional creative effects, build the matching Effects package from this
checkout and add the local feed to your consuming project.

```powershell
$feed = Join-Path (Get-Location) "artifacts/local-feed"
dotnet pack src/Bzs.Blazor.Effects -c Release -o $feed
```

In the consuming project's directory, use the absolute feed path from the
previous step.

```powershell
dotnet add package Bzs.Blazor.Effects --version 0.10.0-preview.1 --no-restore
dotnet restore "-p:RestoreAdditionalProjectSources=$feed"
```

Use `@using Bzs.Blazor` for core controls and `@using Bzs.Blazor.Effects`
where you use that package. Include the core stylesheet and your application's
generated stylesheet as shown in the [installation guide](docs/migration/installation.md).
For an Interactive Auto application, register the library in both startup projects.

```csharp
builder.Services.AddBzsBlazor();
```

The registration establishes the library's standard .NET localization support.
Consumer applications continue to choose render modes, theme persistence, and
their own application-localization policy.

## Component coverage

The package includes theme and layout foundations, EditForm-integrated inputs,
feedback and overlay components, tabs, and the following productivity modules:

- Anchored `BzsPopover`, `BzsTooltip`, `BzsMenu`, and `BzsContextMenu`
  interaction.
- `BzsNavMenu`, `BzsBreadcrumbs`, and controlled `BzsPagination` navigation.
- `BzsSkeleton`, `BzsBadge`, `BzsChip`, and `BzsAvatar` status primitives.
- Provider-backed `BzsAutocomplete<TValue>` and validated `BzsFileUpload`
  selection.
- `BzsDataGrid<TItem>` with accepted query, selection and layout state, virtual
  windows, row and batch editing, grouping, trees, clipboard and CSV export.
- [Optional effects](src/Bzs.Blazor.Effects/README.md) including layered effects,
  graphics surfaces, galleries and navigation.

The bilingual catalog includes a searchable component index, interactive
examples, copyable Razor, Material Lab, Effects Lab and end-to-end scenarios.
The [reference authoring guide](samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/README.md)
describes how to add a destination.

## Run the Demo with Aspire

The Aspire AppHost orchestrates the Demo without adding Aspire dependencies to
the `Bzs.Blazor` runtime package. Start it from the repository root:

```powershell
aspire run
```

The repository-level `aspire.config.json` selects the Demo AppHost. Open the
`bzs-demo` endpoint from the Aspire dashboard. For a parallel local instance
with randomized ports and isolated user secrets, run `aspire run --isolated`.

## GitHub Pages Demo

After GitHub Pages is enabled, the workflow publishes the static demo to
[`https://breezesea1.github.io/Bzs.Blazor/`](https://breezesea1.github.io/Bzs.Blazor/).
The site runs entirely as Interactive WebAssembly and therefore demonstrates
only browser-hosted routes; the Static SSR, Interactive Server, and Interactive
Auto routes remain available through the Aspire-hosted demo above.

The Pages workflow deploys automatically from `main` only while the repository
is public. While the repository is private, push-triggered runs are skipped
because Pages is unavailable under the current repository plan. After Pages is
enabled, make a new `main` commit to deploy.

## Localization convention

Library-owned strings use standard `.resx` resource sets. The neutral resource
is English and acts as the fallback; Simplified Chinese companions use the
`.zh-Hans.resx` suffix. Resource marker types and their matching resources live
under `Localization/` in the RCL so public component namespaces remain
`Bzs.Blazor`. Each component adds only the resource keys it owns.

## Package contents

The package includes XML documentation, a portable symbol package, deterministic
build settings, and a `LICENSE` file containing the project MIT license plus
Lucide and Feather attribution. Source Link maps package sources to the
[GitHub repository](https://github.com/Breezesea1/Bzs.Blazor). The package is
in `0.x` development, where documented breaking changes remain possible.

## Publishing

The existing GitHub Actions publication workflow handles the core package and
symbols through the protected `nuget-production` environment. The local gate
verifies both packages. A coordinated publication of the optional package
requires a separate release decision and a corresponding workflow update.

Publication uses NuGet.org Trusted Publishing. Configure a GitHub policy for
`Breezesea1/Bzs.Blazor`, workflow `publish-nuget.yml`, and environment
`nuget-production`, then set the environment variable `NUGET_USERNAME` to the
NuGet.org profile username that created the policy (not an email address or
package owner name). GitHub Actions exchanges its
OIDC identity for a short-lived NuGet key; no long-lived NuGet API key is stored.

## Local verification

```text
dotnet restore Bzs.Blazor.slnx
dotnet build Bzs.Blazor.slnx --configuration Release --no-restore
dotnet test Bzs.Blazor.slnx --configuration Release --no-build
dotnet pack src/Bzs.Blazor/Bzs.Blazor.csproj --configuration Release --no-build
dotnet pack src/Bzs.Blazor.Effects/Bzs.Blazor.Effects.csproj --configuration Release --no-build
```

Run the complete browser, package-only consumer, trimming, and WebAssembly AOT
release gate with:

```powershell
pwsh scripts/verify-release.ps1
```

Visual regression baselines are owned by the pinned Linux CI environment
(ADR-0029): they are captured and compared there after installing the pinned
fonts and the repository-owned fontconfig, and updated only through the manual
`Refresh visual baselines` workflow. The Windows branded-browser jobs are
functional-only. Because another operating system rasterizes full-page pixels
differently, the local pixel comparison is not a correctness gate off Linux, so
`verify-release.ps1` skips visual regression by default on non-Linux hosts and
prints a warning. Run `pwsh scripts/verify-release.ps1 -IncludeVisualRegression`
to force the advisory comparison anywhere, and `-SkipVisualRegression` to skip
it explicitly; the Linux CI visual jobs stay strict and unchanged.

See the [release history](docs/releases/) for previous versions.
