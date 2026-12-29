# Bzs.Blazor redesign verification

[Specification #49](https://github.com/Breezesea1/Bzs.Blazor/issues/49) · [Visual rules](../specs/2026-12-27-bzs-blazor-visual-system.md) · [Delivery plan](../plans/2026-12-27-bzs-blazor-redesign.md) · [Preview notes](../releases/0.10.0-preview.1.md)

## Local candidate verification

Both local packages use `0.10.0-preview.1`. The version identifies this preview for
installation and upgrade tests. No release, tag or feed update was made.

- Local Git HEAD was `a4ffd0cee99fbb30dc46ae533d2dd76daf5b1f2b`, the 0.7.0 migration point.
- The working tree also incorporated source changes from upstream `70f5109af82e5978079a797c05da4f6efdee5887` (0.9.3). It retained the local design and the 11 checked-in baseline images. The new design decisions occupy ADRs [0042](../adr/0042-use-layered-glass-and-shared-interaction-light.md), [0043](../adr/0043-ship-creative-effects-as-an-optional-package.md), [0044](../adr/0044-compose-appearance-across-theme-scopes.md), [0045](../adr/0045-resolve-geometry-and-depth-by-surface-role.md) and [0046](../adr/0046-control-grid-query-selection-and-layout-independently.md).
- The build inputs included uncommitted changes. Checking out either commit alone will produce a different build. The [verification script](../../scripts/verify-release.ps1) hashes a sorted manifest of tracked and untracked build inputs at both ends of the run. Package hashes identify the actual archives tested.

## Compatibility

The [migration inventory](component-migration.md) maps all 51 original components
to their compiled reference examples. The current catalog has 92 core and 14
optional Effects component destinations. The [upgrade guide](../migration/upgrade.md)
and [package rehearsal](../../scripts/upgrade-consumer/README.md) cover 0.7.0 callers,
application-owned state, unknown versions and rollback.

The comparison below counts distinct declaration lines after applying removal
markers to the shipped and unshipped API files. It includes individual accessors,
enum values and changed signatures. The numbers do not count components.

| Public API declarations | Count |
| --- | ---: |
| 0.7.0 core | 1,624 |
| Preview core | 2,624 |
| Old declarations replaced or removed | 96 |
| New or changed core declarations | 1,096 |
| Preview Effects | 328 |

The 96 old declarations cover 22 types. The 37 explicit `*REMOVED*` entries only
describe the shipped portion of that change. Follow the mappings for
[appearance](../migration/appearance.md), [feedback](../migration/feedback.md)
and [grid state](../migration/grid.md). The three independent grid proposals
are especially important when a provider rejects a request or an old layout
refers to a retired field.

## Reproduction

Use the same working tree, .NET SDK 10.0.302, the WebAssembly build tools,
PowerShell 7 and the [browser prerequisites](../browser-test-matrix.md).
The release script recreates `artifacts/release`. Preserve a previous run
elsewhere before repeating it.

```powershell
./scripts/verify-release.ps1 -Configuration Release -MeasureGraphics
```

The durable record below summarizes the local run. The script writes detailed
results to `artifacts/release/verification-summary.md`, test reports under
`solution-tests`, `browser-matrix`, `graphics` and `package-consumer-tests`,
and Chromium trace files under `graphics/traces`. These directories and the
archives in `packages` are local build outputs. A new build needs fresh evidence.

## Verified inputs and results

Release input SHA-256 `415291E45A2E910544AE21285C43AC51A1CDDF223799815A2A29BE89DF64E4A3` was unchanged at both ends of the local run.
The digest covers build inputs and migration material. The inspection notes and
local review pages are generated separately and identify the same inputs.

| Local check | Passed | Scope |
| --- | ---: | --- |
| Release build and unit tests | 840 | Both libraries and the catalog solution |
| Regular Chromium browser cases | 643 | Server, standalone WebAssembly and applicable render modes |
| Browser matrix | 7 | Chromium, Chrome, Edge, Firefox, WebKit, mobile Chrome and mobile Safari profiles |
| Graphics | 3 | 45 marked windows, 10 paired Lab readings, 24 resource samples and 6 post-GC observations |
| Consumer from local packages | 35 | Server, WebAssembly and Auto |
| Core-only browser checks | 16 | Package boundary, exports, migration, optical editing, card and field layout |
| Combined browser checks | 38 | Local Effects resources, export replay, composition and degraded paths |
| Published core consumer | 35 | Production assets and interactions |
| Published navigation | 4 | Both combinations including trimmed and AOT |
| Static asset integrity | 4 | Both combinations at build and publish |

The 20 Release reports contain 1,625 passing executions. The ten package
reports account for 132 of them. Across the reports, 90 conditional entries
refer to the same 48 distinct methods that the normal browser suite skipped.
In the applicable configurations, 42 matched a passing test name exactly.
The six remaining methods were parameterised. All 15 argument combinations
declared in their source files matched passing results.

The separate optical checks and screenshot comparisons are outside those
totals. The two native CSS failures and 11 image mismatches are detailed
below. The build log contained 4
`ASPIRE010` warning occurrences because the Demo AppHost disables the Aspire CLI bundle.
No IL2xxx or IL3050 warnings were found.

### Packages and application sizes

The core package uses only the ASP.NET Core Components Web and localization
dependencies. Effects references core at the preview version. The release
script checked the content and hashes of both installed packages. Its
temporary projects compiled 182 core and
28 additional Effects Razor examples.
The custom theme paths exercise generated C#, nonce-protected runtime CSS
and a separate external stylesheet. The built-in styles run with
`style-src 'self'`. Core-only checks reject Effects resource requests.

| Package | Bytes | Limit in bytes | Remaining | SHA-256 |
| --- | ---: | ---: | ---: | --- |
| `Bzs.Blazor.0.10.0-preview.1.nupkg` | 569,286 | 573,440 | 4,154 | `9F140CE29FBE3C65D4090171D5E573F7D1A27B81A2CC89A57FF9E719D95D2870` |
| `Bzs.Blazor.0.10.0-preview.1.snupkg` | 347,697 | 360,448 | 12,751 | `6120E3B07B923F0491F3773FD46A68B4E6F361C0E69EBF3AB396F0581F1C4DD9` |
| `Bzs.Blazor.Effects.0.10.0-preview.1.nupkg` | 84,738 | 90,112 | 5,374 | `C792A1A9944411FD2CE8D41759D4C97B7D9B2F29D64FAECB9B1CABF8FA96A355` |
| `Bzs.Blazor.Effects.0.10.0-preview.1.snupkg` | 39,146 | 40,960 | 1,814 | `00579A27EEDA5C8DEBE8486AED8786FD035305729DFE084C56EDEB6B29C5B5CE` |

| Published WebAssembly `_framework` | Bytes | Remaining under 40 MiB |
| --- | ---: | ---: |
| Core trimmed | 16,013,321 | 25,929,719 |
| Core AOT | 40,972,034 | 971,006 |
| Combined trimmed | 16,048,272 | 25,894,768 |
| Combined AOT | 41,057,369 | 885,671 |

The packaged optical grid journey ran with glass enabled and disabled in both
combinations. It covered keyboard selection, focus return, the invalid draft,
loss of the source, correction, save and retention of the accepted selection
and layout. The separate archive migration checked declined and accepted
query, selection and layout updates. A saved view with an unknown version
left the accepted one intact.

The catalog report includes the 212 light and dark component previews,
216 optical close-ups taken through the live comparison controls, the six
editor examples in three states per scheme and fresh installations
from empty package caches. Three independent static reviews identified 11 risks in grid
scrolling, focus, optical field geometry, card overlays and positioned
controls. Reproduction and retesting were done locally. The last five
were also exercised in installed-package sessions. Browser results and
pixel measurements below come from local runs.

### Review the local result

Open `artifacts/visual-review/index.html` or extract
`artifacts/Bzs.Blazor-0.10.0-preview.1-visual-review.zip` and open its
`index.html`. The review is a separate snapshot of this candidate. Running
the release script alone does not regenerate it.

- Drag the lens across the background and switch to the calibration pattern.
  The lens starts at 32px for demonstration. The form comparison at
  `index.html#panel` uses the 10px component refraction and 18px blur defaults.
- Use `components.html#optical-background/detail` to compare the same preview
  with blur or refraction disabled. Hold the comparison button to see the
  default again. `fields.html#try` also accepts local edits.
- Use `verification.html#measure/icon-button` to compare the three engines.
  The same page links the 116 work items to the matching passing methods.
  `evidence.html` shows the stored images and the Ubuntu comparisons.

The snapshot contains 532 PNG files. Preview captures come from the running
demo. The interactive lens and field demonstrations reuse the local optics
module outside Blazor. The test reports cover the Blazor application and
the installed packages. The review archive and four NuGet files are listed
in `artifacts/Bzs.Blazor-0.10.0-preview.1.sha256` with paths relative to
`artifacts`.

### Evidence boundaries

- The [catalog report](catalog-inventory.md) records contrast samples, keyboard
  and touch interactions, source loss, disconnection, control states and
  screenshot comparisons. These are automated browser and rendered-image
  checks. Screen readers and physical devices were outside this run.
- The [graphics report](graphics-cost.md) compares the browser trace to the
  Lab, including source reuse, idle work and release of tracked handles.
  The timings use software rendering. They do not predict device GPU timing
  or bound long-term heap growth.
- In the live catalog, disabling blur and refraction separately affected
  all 78 measured surfaces per engine across 36 previews in two schemes.
  Restoring the defaults reproduced the original surface pixels in all
  234 observations. See the [catalog inspection](catalog-inventory.md)
  for per-engine measurements, the small action controls and the
  half-opacity image regression.
- A separate 63-case optical selection in each of Firefox and WebKit passed
  62 cases in each. Both failed the same static screenshot check for native
  CSS blur over ordinary page content. The independent display probe showed
  actual blur in Firefox but no blur on the WebKit test platform. Explicit
  optical backgrounds passed on both. The release matrix covers a smaller
  representative journey on each browser.
- All 11 local screenshot comparisons differed from the stored reference
  images. The Windows and local Ubuntu comparisons are advisory. The
  [authoritative CI run](../adr/0029-own-visual-baselines-on-ci-linux-with-pinned-fonts.md)
  and review of any proposed replacements remain open. No shared image or
  comparison threshold changed.
- The local preview does not enable dual-package publication. The current
  NuGet workflow targets core. An authorised release needs a publishing
  plan for Effects and a committed source revision for Source Link.

### Traceability

The last read-only tracker snapshot at 2026-12-28 00:42 UTC matched the original
issue bodies and relationships. All 117 issues were open, with no assignees
or comments, and no open pull requests were listed. The 116 children have
348 acceptance criteria and 242 direct dependencies. The dependency graph
admits an order covering every child. Tracker status is separate from
local implementation evidence.

The 41 groups below have 165 references to
135 distinct test files. Each referenced file
had at least one matching class and method that passed on this candidate.
The union of those matches contains 776 distinct test methods. These
links help locate evidence for a behaviour shared by several issues. They
do not assign a unique automated test to each acceptance criterion.

## Work items and evidence

The numbers below are GitHub issue numbers. The title numbers run from 01 through 116.
The dependency snapshot had 242 direct prerequisites and no cycles. The three roll-ups
are #86, #92 and #165. Each work item appears once. The story numbers come from
the child issues and cover all 100 stories in #49. Links point to the test source
files that exercise each group. Several files contribute to the same test class.

### P0 · Package boundaries and migration

[Installation](../migration/installation.md)

| Issues | User stories | Observable behaviour | Test sources |
| --- | --- | --- | --- |
| [#50](https://github.com/Breezesea1/Bzs.Blazor/issues/50) [#51](https://github.com/Breezesea1/Bzs.Blazor/issues/51) | 1–10, 84, 98–99 | Install core alone, register twice, use static and interactive forms, add Halo on demand | [BzsBlazorServiceCollectionExtensions](../../tests/Bzs.Blazor.Tests/BzsBlazorServiceCollectionExtensionsTests.cs) · [Forms](../../tests/Bzs.Blazor.Tests/FormsTests.cs) · [EffectsPackageSmoke](../../tests/Bzs.Blazor.BrowserTests/EffectsPackageSmokeTests.cs) |
| [#52](https://github.com/Breezesea1/Bzs.Blazor/issues/52) [#53](https://github.com/Breezesea1/Bzs.Blazor/issues/53) | 6–7, 9–10, 12–15 | Separate treatment, intent and size. Apply a typed theme under the host style policy | [Button](../../tests/Bzs.Blazor.Tests/ButtonTests.cs) · [Theme](../../tests/Bzs.Blazor.Tests/ThemeTests.cs) · [Appearance](../../tests/Bzs.Blazor.BrowserTests/AppearanceTests.cs) · [MaterialPackage](../../tests/Bzs.Blazor.BrowserTests/MaterialPackageTests.cs) |
| [#54](https://github.com/Breezesea1/Bzs.Blazor/issues/54) | 85–90 | Edit and copy an Icon example in either language on both hosts | [Icon](../../tests/Bzs.Blazor.Tests/IconTests.cs) · [IconDestination](../../tests/Bzs.Blazor.BrowserTests/IconDestinationTests.cs) |

### P1 · Scopes, geometry and overlays

[Appearance](../migration/appearance.md) · [Overlays](../migration/overlays.md)

| Issues | User stories | Observable behaviour | Test sources |
| --- | --- | --- | --- |
| [#55](https://github.com/Breezesea1/Bzs.Blazor/issues/55) | 11, 15, 23–24, 36 | Check the rendered type scale, composited colours and icons | [DesignScale](../../tests/Bzs.Blazor.BrowserTests/DesignScaleTests.cs) · [IconDestination](../../tests/Bzs.Blazor.BrowserTests/IconDestinationTests.cs) |
| [#56](https://github.com/Breezesea1/Bzs.Blazor/issues/56) [#57](https://github.com/Breezesea1/Bzs.Blazor/issues/57) [#58](https://github.com/Breezesea1/Bzs.Blazor/issues/58) | 12–13, 16–17, 20–22, 25, 27, 36 | Inherit settings, vary density and size, resolve geometry by role | [Theme](../../tests/Bzs.Blazor.Tests/ThemeTests.cs) · [Surface](../../tests/Bzs.Blazor.Tests/SurfaceTests.cs) · [Appearance](../../tests/Bzs.Blazor.BrowserTests/AppearanceTests.cs) |
| [#59](https://github.com/Breezesea1/Bzs.Blazor/issues/59) [#60](https://github.com/Breezesea1/Bzs.Blazor/issues/60) | 18–19, 53–54 | Carry the trigger scope into option lists and resolve service content at the overlay host | [ScopedOverlay](../../tests/Bzs.Blazor.BrowserTests/ScopedOverlayTests.cs) · [ServiceAppearance](../../tests/Bzs.Blazor.Tests/ServiceAppearanceTests.cs) · [OverlayDemo](../../tests/Bzs.Blazor.BrowserTests/OverlayDemoTests.cs) |

### P2 · Materials, light and optics

[Optics](../migration/optics.md)

| Issues | User stories | Observable behaviour | Test sources |
| --- | --- | --- | --- |
| [#61](https://github.com/Breezesea1/Bzs.Blazor/issues/61) [#62](https://github.com/Breezesea1/Bzs.Blazor/issues/62) [#63](https://github.com/Breezesea1/Bzs.Blazor/issues/63) | 25–26, 28–31, 33, 35, 40 | Share glass, Interaction Light and motion. Keep selection, focus and errors visible together | [Surface](../../tests/Bzs.Blazor.Tests/SurfaceTests.cs) · [Appearance](../../tests/Bzs.Blazor.BrowserTests/AppearanceTests.cs) · [ChoiceMotion](../../tests/Bzs.Blazor.BrowserTests/ChoiceMotionTests.cs) · [GraphicsCost](../../tests/Bzs.Blazor.BrowserTests/GraphicsCostTests.cs) · [GlassTreatment](../../tests/Bzs.Blazor.BrowserTests/GlassTreatmentTests.cs) |
| [#64](https://github.com/Breezesea1/Bzs.Blazor/issues/64) [#65](https://github.com/Breezesea1/Bzs.Blazor/issues/65) | 28, 37, 39–40 | Use a shared source for core refraction. Lose and restore graphics while editing | [OpticalBackground](../../tests/Bzs.Blazor.BrowserTests/OpticalBackgroundTests.cs) · [OpticalRefraction](../../tests/Bzs.Blazor.BrowserTests/OpticalRefractionTests.cs) · [OpticalField](../../tests/Bzs.Blazor.BrowserTests/OpticalFieldTests.cs) · [Installed layout](../../tests/Bzs.Blazor.BrowserTests/MaterialPackageTests.Layout.cs) · [OpticalRecovery](../../tests/Bzs.Blazor.BrowserTests/OpticalRecoveryTests.cs) · [OpticalLifecycle](../../tests/Bzs.Blazor.BrowserTests/OpticalLifecycleTests.cs) |

### P3 · Reference controls and Material Lab

[Choice](../migration/choice.md) · [Entry](../migration/entry.md)

| Issues | User stories | Observable behaviour | Test sources |
| --- | --- | --- | --- |
| [#66](https://github.com/Breezesea1/Bzs.Blazor/issues/66) [#67](https://github.com/Breezesea1/Bzs.Blazor/issues/67) [#68](https://github.com/Breezesea1/Bzs.Blazor/issues/68) [#69](https://github.com/Breezesea1/Bzs.Blazor/issues/69) | 8, 10, 12, 18, 25–26, 31–35, 53 | Migrate action and entry controls. Reject a proposal without losing the accepted value | [Button](../../tests/Bzs.Blazor.Tests/ButtonTests.cs) · [EntryText](../../tests/Bzs.Blazor.Tests/EntryTextTests.cs) · [ChoiceRating](../../tests/Bzs.Blazor.Tests/ChoiceRatingTests.cs) · [SelectInteraction](../../tests/Bzs.Blazor.Tests/SelectInteractionTests.cs) · [ScopedOverlay](../../tests/Bzs.Blazor.BrowserTests/ScopedOverlayTests.cs) |
| [#70](https://github.com/Breezesea1/Bzs.Blazor/issues/70) [#71](https://github.com/Breezesea1/Bzs.Blazor/issues/71) [#72](https://github.com/Breezesea1/Bzs.Blazor/issues/72) | 11, 19, 26–27, 37, 39, 52, 54, 91–92 | Dismiss and restore focus. Keep an invalid draft when optical rendering becomes unavailable | [OverlayDemo](../../tests/Bzs.Blazor.BrowserTests/OverlayDemoTests.cs) · [NavigationDrawerLifecycle](../../tests/Bzs.Blazor.BrowserTests/NavigationDrawerLifecycleTests.cs) · [MaterialLab](../../tests/Bzs.Blazor.BrowserTests/MaterialLabTests.cs) |
| [#73](https://github.com/Breezesea1/Bzs.Blazor/issues/73) [#74](https://github.com/Breezesea1/Bzs.Blazor/issues/74) | 9, 93–94, 99 | Round-trip JSON and use the exported C#, CSS and Razor separately | [ThemeExport](../../tests/Bzs.Blazor.Tests/ThemeExportTests.cs) · [MaterialExport](../../tests/Bzs.Blazor.Tests/MaterialExportTests.cs) · [MaterialPackage](../../tests/Bzs.Blazor.BrowserTests/MaterialPackageTests.cs) · [MaterialLab](../../tests/Bzs.Blazor.BrowserTests/MaterialLabTests.cs) |

### P4 · Existing catalog and public contracts

[Navigation layout](../migration/navigation-layout.md) · [Feedback](../migration/feedback.md)

[Original component inventory](component-migration.md) · [Upgrade rehearsal](../../scripts/upgrade-consumer/README.md)

| Issues | User stories | Observable behaviour | Test sources |
| --- | --- | --- | --- |
| [#75](https://github.com/Breezesea1/Bzs.Blazor/issues/75) [#76](https://github.com/Breezesea1/Bzs.Blazor/issues/76) [#77](https://github.com/Breezesea1/Bzs.Blazor/issues/77) [#78](https://github.com/Breezesea1/Bzs.Blazor/issues/78) | 8, 18, 24, 33, 53 | Preserve native field semantics, date navigation and selection when requests finish out of order | [EntryStructured](../../tests/Bzs.Blazor.Tests/EntryStructuredTests.cs) · [FileUpload](../../tests/Bzs.Blazor.Tests/FileUploadTests.cs) · [DatePeriodMenuState](../../tests/Bzs.Blazor.Tests/DatePeriodMenuStateTests.cs) · [Autocomplete](../../tests/Bzs.Blazor.Tests/AutocompleteTests.cs) · [FormsAndFeedback](../../tests/Bzs.Blazor.BrowserTests/FormsAndFeedbackTests.cs) · [ReferenceInputsSchedule](../../tests/Bzs.Blazor.BrowserTests/ReferenceInputsScheduleTests.cs) |
| [#79](https://github.com/Breezesea1/Bzs.Blazor/issues/79) [#80](https://github.com/Breezesea1/Bzs.Blazor/issues/80) [#81](https://github.com/Breezesea1/Bzs.Blazor/issues/81) | 18, 20–21, 23–24, 27, 32, 36, 53 | Migrate overlays, shell navigation, responsive drawers and tabs | [Menu](../../tests/Bzs.Blazor.Tests/MenuTests.cs) · [Popover](../../tests/Bzs.Blazor.Tests/PopoverTests.cs) · [Navigation](../../tests/Bzs.Blazor.Tests/NavigationTests.cs) · [Layout](../../tests/Bzs.Blazor.Tests/LayoutTests.cs) · [NavigationDrawerShowcase](../../tests/Bzs.Blazor.BrowserTests/NavigationDrawerShowcaseTests.cs) · [TabsDemo](../../tests/Bzs.Blazor.BrowserTests/TabsDemoTests.cs) |
| [#82](https://github.com/Breezesea1/Bzs.Blazor/issues/82) [#83](https://github.com/Breezesea1/Bzs.Blazor/issues/83) [#84](https://github.com/Breezesea1/Bzs.Blazor/issues/84) | 10, 13, 20, 23, 26, 29, 34, 54 | Align records, feedback and grid states with the shared palette and depth | [EmptyStateAndChoice](../../tests/Bzs.Blazor.Tests/EmptyStateAndChoiceTests.cs) · [FeedbackAndToast](../../tests/Bzs.Blazor.Tests/FeedbackAndToastTests.cs) · [DataGrid](../../tests/Bzs.Blazor.Tests/DataGridTests.cs) · [ProductivityDemo](../../tests/Bzs.Blazor.BrowserTests/ProductivityDemoTests.cs) |
| [#85](https://github.com/Breezesea1/Bzs.Blazor/issues/85) [#86](https://github.com/Breezesea1/Bzs.Blazor/issues/86) | 10–13, 29, 36, 98 | Retire the old appearance and theme API. Account for the 51 original components and rehearse the upgrade | [PublicApiContract](../../tests/Bzs.Blazor.Tests/PublicApiContractTests.cs) · [ReferenceInventory](../../tests/Bzs.Blazor.Tests/ReferenceInventoryTests.cs) · [UpgradePackage](../../tests/Bzs.Blazor.BrowserTests/UpgradePackageTests.cs) |

### P5 · DataGrid and data workflows

[Grid](../migration/grid.md) · [Grid workflows](../migration/grid-workflows.md) · [Grid editing](../migration/grid-editing.md)

| Issues | User stories | Observable behaviour | Test sources |
| --- | --- | --- | --- |
| [#87](https://github.com/Breezesea1/Bzs.Blazor/issues/87) [#88](https://github.com/Breezesea1/Bzs.Blazor/issues/88) [#89](https://github.com/Breezesea1/Bzs.Blazor/issues/89) [#90](https://github.com/Breezesea1/Bzs.Blazor/issues/90) [#91](https://github.com/Breezesea1/Bzs.Blazor/issues/91) [#92](https://github.com/Breezesea1/Bzs.Blazor/issues/92) | 7, 10, 55–61, 63, 65–66, 72 | Control Grid Query, Grid Selection and Grid Layout independently for local and remote data | [DataGridClientQuery](../../tests/Bzs.Blazor.Tests/DataGridClientQueryTests.cs) · [DataGridProvider](../../tests/Bzs.Blazor.Tests/DataGridProviderTests.cs) · [DataGridProviderSession](../../tests/Bzs.Blazor.Tests/DataGridProviderSessionTests.cs) · [GridFlowLayout](../../tests/Bzs.Blazor.Tests/GridFlowLayoutTests.cs) · [UpgradeView](../../tests/Bzs.Blazor.Tests/UpgradeViewTests.cs) |
| [#93](https://github.com/Breezesea1/Bzs.Blazor/issues/93) [#94](https://github.com/Breezesea1/Bzs.Blazor/issues/94) [#95](https://github.com/Breezesea1/Bzs.Blazor/issues/95) [#96](https://github.com/Breezesea1/Bzs.Blazor/issues/96) | 56–59, 63–66 | Apply compound conditions, select cross-page ranges, reorder columns and restore saved views | [GridFlowFilter](../../tests/Bzs.Blazor.Tests/GridFlowFilterTests.cs) · [GridFlowRange](../../tests/Bzs.Blazor.Tests/GridFlowRangeTests.cs) · [GridFlowLayout](../../tests/Bzs.Blazor.Tests/GridFlowLayoutTests.cs) · [GridFlowView](../../tests/Bzs.Blazor.Tests/GridFlowViewTests.cs) · [AnalysisViewBrowser](../../tests/Bzs.Blazor.BrowserTests/AnalysisViewBrowserTests.cs) |
| [#97](https://github.com/Breezesea1/Bzs.Blazor/issues/97) [#98](https://github.com/Breezesea1/Bzs.Blazor/issues/98) [#99](https://github.com/Breezesea1/Bzs.Blazor/issues/99) | 52, 59–60, 62, 70 | Virtualize local and remote windows. Retain keyboard identity and handle clipboard denial | [GridFlowVirtual](../../tests/Bzs.Blazor.Tests/GridFlowVirtualTests.cs) · [GridFlowWindowProvider](../../tests/Bzs.Blazor.Tests/GridFlowWindowProviderTests.cs) · [GridFlowKeyboard](../../tests/Bzs.Blazor.Tests/GridFlowKeyboardTests.cs) · [GridVirtualOffset](../../tests/Bzs.Blazor.BrowserTests/GridVirtualOffsetTests.cs) |
| [#100](https://github.com/Breezesea1/Bzs.Blazor/issues/100) [#101](https://github.com/Breezesea1/Bzs.Blazor/issues/101) [#102](https://github.com/Breezesea1/Bzs.Blazor/issues/102) | 8, 67 | Validate individual cells, rows and batches before accepting edits | [GridEdit](../../tests/Bzs.Blazor.Tests/GridEditTests.cs) · [GridEditBrowser](../../tests/Bzs.Blazor.BrowserTests/GridEditBrowserTests.cs) · [BatchDetailsBrowser](../../tests/Bzs.Blazor.BrowserTests/BatchDetailsBrowserTests.cs) |
| [#103](https://github.com/Breezesea1/Bzs.Blazor/issues/103) [#104](https://github.com/Breezesea1/Bzs.Blazor/issues/104) [#105](https://github.com/Breezesea1/Bzs.Blazor/issues/105) | 50, 68–69, 71–72 | Expand groups, details and trees. Recalculate aggregates and export the selected CSV scope | [GridAggregateRefresh](../../tests/Bzs.Blazor.Tests/GridAggregateRefreshTests.cs) · [GridAnalysis](../../tests/Bzs.Blazor.Tests/GridAnalysisTests.cs) · [GridAnalysisBrowser](../../tests/Bzs.Blazor.BrowserTests/GridAnalysisBrowserTests.cs) · [GridFlowCsv](../../tests/Bzs.Blazor.Tests/GridFlowCsvTests.cs) |

### P6 · General purpose components

[Commands](../migration/commands.md) · [Date and range](../migration/date-and-range.md) · [Collection inputs](../migration/collection-inputs.md) · [Records](../migration/records.md)

| Issues | User stories | Observable behaviour | Test sources |
| --- | --- | --- | --- |
| [#106](https://github.com/Breezesea1/Bzs.Blazor/issues/106) [#107](https://github.com/Breezesea1/Bzs.Blazor/issues/107) [#108](https://github.com/Breezesea1/Bzs.Blazor/issues/108) [#109](https://github.com/Breezesea1/Bzs.Blazor/issues/109) | 41–42, 52 | Compose text, actions and split buttons, resize a workspace, preserve a card’s aspect ratio | [CommandControls](../../tests/Bzs.Blazor.Tests/CommandControlsTests.cs) · [CommandControlsSplit](../../tests/Bzs.Blazor.Tests/CommandControlsSplitTests.cs) · [StructureSplitterBrowser](../../tests/Bzs.Blazor.BrowserTests/StructureSplitterBrowserTests.cs) · [StructureSurfaceBrowser](../../tests/Bzs.Blazor.BrowserTests/StructureSurfaceBrowserTests.cs) |
| [#110](https://github.com/Breezesea1/Bzs.Blazor/issues/110) [#111](https://github.com/Breezesea1/Bzs.Blazor/issues/111) [#112](https://github.com/Breezesea1/Bzs.Blazor/issues/112) | 43–44, 52 | Preserve a tree path, open steps and dispatch commands with the keyboard | [StructureTreeBrowser](../../tests/Bzs.Blazor.BrowserTests/StructureTreeBrowserTests.cs) · [StructureWorkflowBrowser](../../tests/Bzs.Blazor.BrowserTests/StructureWorkflowBrowserTests.cs) · [StructureCommandBrowser](../../tests/Bzs.Blazor.BrowserTests/StructureCommandBrowserTests.cs) · [ReferenceInputsChoices](../../tests/Bzs.Blazor.BrowserTests/ReferenceInputsChoicesTests.cs) |
| [#113](https://github.com/Breezesea1/Bzs.Blazor/issues/113) [#114](https://github.com/Breezesea1/Bzs.Blazor/issues/114) [#115](https://github.com/Breezesea1/Bzs.Blazor/issues/115) | 45 | Choose a range, rating and colour with pointer or keyboard and retain the draft | [ChronosSlider](../../tests/Bzs.Blazor.Tests/ChronosSliderTests.cs) · [ChoiceRatingBrowser](../../tests/Bzs.Blazor.BrowserTests/ChoiceRatingBrowserTests.cs) · [ColorDraftBrowser](../../tests/Bzs.Blazor.BrowserTests/ColorDraftBrowserTests.cs) |
| [#116](https://github.com/Breezesea1/Bzs.Blazor/issues/116) [#117](https://github.com/Breezesea1/Bzs.Blazor/issues/117) [#118](https://github.com/Breezesea1/Bzs.Blazor/issues/118) | 46–47 | Edit time, date, date range, masks and PIN length through an EditContext | [ChronosTime](../../tests/Bzs.Blazor.Tests/ChronosTimeTests.cs) · [ChronosRange](../../tests/Bzs.Blazor.Tests/ChronosRangeTests.cs) · [ChronosScheduleBrowser](../../tests/Bzs.Blazor.BrowserTests/ChronosScheduleBrowserTests.cs) · [MixedMaskBrowser](../../tests/Bzs.Blazor.BrowserTests/MixedMaskBrowserTests.cs) · [ReferenceInputsChoices](../../tests/Bzs.Blazor.BrowserTests/ReferenceInputsChoicesTests.cs) |
| [#119](https://github.com/Breezesea1/Bzs.Blazor/issues/119) [#120](https://github.com/Breezesea1/Bzs.Blazor/issues/120) [#121](https://github.com/Breezesea1/Bzs.Blazor/issues/121) [#122](https://github.com/Breezesea1/Bzs.Blazor/issues/122) | 47–49 | Edit tags, filter hierarchical choices, ignore stale responses and virtualize lists | [CollectionTagInput](../../tests/Bzs.Blazor.Tests/CollectionTagInputTests.cs) · [CollectionTreeSelect](../../tests/Bzs.Blazor.Tests/CollectionTreeSelectTests.cs) · [CollectionCascader](../../tests/Bzs.Blazor.Tests/CollectionCascaderTests.cs) · [CollectionList](../../tests/Bzs.Blazor.Tests/CollectionListTests.cs) · [CollectionBrowser](../../tests/Bzs.Blazor.BrowserTests/CollectionBrowserTests.cs) |
| [#123](https://github.com/Breezesea1/Bzs.Blazor/issues/123) [#124](https://github.com/Breezesea1/Bzs.Blazor/issues/124) [#125](https://github.com/Breezesea1/Bzs.Blazor/issues/125) [#126](https://github.com/Breezesea1/Bzs.Blazor/issues/126) | 49–50 | Render records, control a carousel, transfer rows and drop files | [RecordDisplayBrowser](../../tests/Bzs.Blazor.BrowserTests/RecordDisplayBrowserTests.cs) · [StructureCarouselBrowser](../../tests/Bzs.Blazor.BrowserTests/StructureCarouselBrowserTests.cs) · [CollectionTransfer](../../tests/Bzs.Blazor.Tests/CollectionTransferTests.cs) · [EntryFileBrowser](../../tests/Bzs.Blazor.BrowserTests/EntryFileBrowserTests.cs) |
| [#127](https://github.com/Breezesea1/Bzs.Blazor/issues/127) [#128](https://github.com/Breezesea1/Bzs.Blazor/issues/128) [#129](https://github.com/Breezesea1/Bzs.Blazor/issues/129) | 51, 54 | Resolve confirmation, notification history and retryable tasks | [Confirmation](../../tests/Bzs.Blazor.Tests/ConfirmationTests.cs) · [StatusPackTask](../../tests/Bzs.Blazor.Tests/StatusPackTaskTests.cs) · [ConfirmationFlow](../../tests/Bzs.Blazor.BrowserTests/ConfirmationFlowTests.cs) · [StatusPackBrowser](../../tests/Bzs.Blazor.BrowserTests/StatusPackBrowserTests.cs) |

### P7 · Creative Effects and Effects Lab

[Creative glass](../migration/creative-glass.md) · [Shaders](../migration/shaders.md) · [Composition](../migration/composition.md) · [Effects lab](../migration/effects-lab.md)

| Issues | User stories | Observable behaviour | Test sources |
| --- | --- | --- | --- |
| [#130](https://github.com/Breezesea1/Bzs.Blazor/issues/130) [#131](https://github.com/Breezesea1/Bzs.Blazor/issues/131) [#132](https://github.com/Breezesea1/Bzs.Blazor/issues/132) [#133](https://github.com/Breezesea1/Bzs.Blazor/issues/133) [#134](https://github.com/Breezesea1/Bzs.Blazor/issues/134) | 38, 73, 75–77, 82, 84 | Opt into effects. Run a local shader, share backgrounds and scale creative lenses | [EffectsPackageSmoke](../../tests/Bzs.Blazor.BrowserTests/EffectsPackageSmokeTests.cs) · [ShaderBackground](../../tests/Bzs.Blazor.BrowserTests/ShaderBackgroundTests.cs) · [ShaderEffectsPackageSmoke](../../tests/Bzs.Blazor.BrowserTests/ShaderEffectsPackageSmokeTests.cs) · [LensEffectsPackageSmoke](../../tests/Bzs.Blazor.BrowserTests/LensEffectsPackageSmokeTests.cs) · [LensMaterial](../../tests/Bzs.Blazor.BrowserTests/LensMaterialTests.cs) |
| [#135](https://github.com/Breezesea1/Bzs.Blazor/issues/135) [#136](https://github.com/Breezesea1/Bzs.Blazor/issues/136) [#137](https://github.com/Breezesea1/Bzs.Blazor/issues/137) [#138](https://github.com/Breezesea1/Bzs.Blazor/issues/138) [#139](https://github.com/Breezesea1/Bzs.Blazor/issues/139) | 74–76, 82 | Compose motion and text, run particles and fluid, recover animated textures | [CompositionMovement](../../tests/Bzs.Blazor.BrowserTests/CompositionMovementTests.cs) · [CompositionText](../../tests/Bzs.Blazor.BrowserTests/CompositionTextTests.cs) · [ParticleEffectsPackageSmoke](../../tests/Bzs.Blazor.BrowserTests/ParticleEffectsPackageSmokeTests.cs) · [ShaderFluid](../../tests/Bzs.Blazor.BrowserTests/ShaderFluidTests.cs) · [ShaderTexture](../../tests/Bzs.Blazor.BrowserTests/ShaderTextureTests.cs) |
| [#140](https://github.com/Breezesea1/Bzs.Blazor/issues/140) [#141](https://github.com/Breezesea1/Bzs.Blazor/issues/141) [#142](https://github.com/Breezesea1/Bzs.Blazor/issues/142) [#143](https://github.com/Breezesea1/Bzs.Blazor/issues/143) [#144](https://github.com/Breezesea1/Bzs.Blazor/issues/144) [#145](https://github.com/Breezesea1/Bzs.Blazor/issues/145) | 78–81, 83 | Preserve hit targets, navigation, accessible status and fallbacks across interrupted transitions | [CompositionEdge](../../tests/Bzs.Blazor.BrowserTests/CompositionEdgeTests.cs) · [CompositionPointer](../../tests/Bzs.Blazor.BrowserTests/CompositionPointerTests.cs) · [EffectsNavigationBrowser](../../tests/Bzs.Blazor.BrowserTests/EffectsNavigationBrowserTests.cs) · [EffectsGalleryStandalone](../../tests/Bzs.Blazor.BrowserTests/EffectsGalleryStandaloneTests.cs) · [PageTransition](../../tests/Bzs.Blazor.BrowserTests/PageTransitionTests.cs) · [CompositionStatus](../../tests/Bzs.Blazor.BrowserTests/CompositionStatusTests.cs) |
| [#146](https://github.com/Breezesea1/Bzs.Blazor/issues/146) [#147](https://github.com/Breezesea1/Bzs.Blazor/issues/147) [#148](https://github.com/Breezesea1/Bzs.Blazor/issues/148) | 95–97 | Change a live preset, observe its frame cadence and reproduce the selected settings | [EffectsLab](../../tests/Bzs.Blazor.BrowserTests/EffectsLabTests.cs) · [EffectsLabExport](../../tests/Bzs.Blazor.Tests/EffectsLabExportTests.cs) · [InteractiveEffectsExport](../../tests/Bzs.Blazor.Tests/InteractiveEffectsExportTests.cs) · [EffectsPackageSmoke](../../tests/Bzs.Blazor.BrowserTests/EffectsPackageSmokeTests.cs) |

### P8 · Bilingual catalog and guided examples

[Optical edit](../migration/optical-edit.md) · [Analysis view](../migration/analysis-view.md) · [Batch details](../migration/batch-details.md) · [Guided workspace](../migration/guided-workspace.md) · [Appointment](../migration/appointment.md) · [Resource assignment](../migration/resource-assignment.md) · [Upgrade](../migration/upgrade.md)

| Issues | User stories | Observable behaviour | Test sources |
| --- | --- | --- | --- |
| [#149](https://github.com/Breezesea1/Bzs.Blazor/issues/149) [#150](https://github.com/Breezesea1/Bzs.Blazor/issues/150) | 11, 85–87 | Install the preview, follow localized guides and reach the design reference from either host | [CatalogGuide](../../tests/Bzs.Blazor.BrowserTests/CatalogGuideTests.cs) · [CatalogFragmentNavigation](../../tests/Bzs.Blazor.BrowserTests/CatalogFragmentNavigationTests.cs) · [StandaloneWebAssemblyNavigation](../../tests/Bzs.Blazor.BrowserTests/StandaloneWebAssemblyNavigationTests.cs) · [DesignScale](../../tests/Bzs.Blazor.BrowserTests/DesignScaleTests.cs) · [ReleaseMetadata](../../tests/Bzs.Blazor.BrowserTests/ReleaseMetadataTests.cs) · [CatalogConsumption](../../tests/Bzs.Blazor.BrowserTests/CatalogConsumptionTests.cs) · [DemoSmoke](../../tests/Bzs.Blazor.BrowserTests/DemoSmokeTests.cs) |
| [#151](https://github.com/Breezesea1/Bzs.Blazor/issues/151) [#152](https://github.com/Breezesea1/Bzs.Blazor/issues/152) | 39, 62, 65, 67, 86–90, 98 | Edit row 2048, restore focus and layout, visit every component destination and copy its example | [OpticalEditBrowser](../../tests/Bzs.Blazor.BrowserTests/OpticalEditBrowserTests.cs) · [ReferenceInventory](../../tests/Bzs.Blazor.Tests/ReferenceInventoryTests.cs) · [ReferenceJourney](../../tests/Bzs.Blazor.BrowserTests/ReferenceJourneyTests.cs) · [CatalogInventory](../../tests/Bzs.Blazor.BrowserTests/CatalogInventoryTests.cs) |
| [#153](https://github.com/Breezesea1/Bzs.Blazor/issues/153) [#154](https://github.com/Breezesea1/Bzs.Blazor/issues/154) | 57, 64–65, 67–71, 88, 90 | Reopen filtered views, inspect all-results CSV, correct grouped batch data | [AnalysisViewBrowser](../../tests/Bzs.Blazor.BrowserTests/AnalysisViewBrowserTests.cs) · [BatchDetailsBrowser](../../tests/Bzs.Blazor.BrowserTests/BatchDetailsBrowserTests.cs) · [BatchDetailsStandaloneBrowser](../../tests/Bzs.Blazor.BrowserTests/BatchDetailsStandaloneBrowserTests.cs) |
| [#155](https://github.com/Breezesea1/Bzs.Blazor/issues/155) [#156](https://github.com/Breezesea1/Bzs.Blazor/issues/156) [#157](https://github.com/Breezesea1/Bzs.Blazor/issues/157) [#158](https://github.com/Breezesea1/Bzs.Blazor/issues/158) | 41–43, 45–51, 88 | Resize panes, book an appointment, assign resources and track repeated report confirmations | [GuidedWorkspaceBrowser](../../tests/Bzs.Blazor.BrowserTests/GuidedWorkspaceBrowserTests.cs) · [AppointmentBrowser](../../tests/Bzs.Blazor.BrowserTests/AppointmentBrowserTests.cs) · [ResourceAssignmentBrowser](../../tests/Bzs.Blazor.BrowserTests/ResourceAssignmentBrowserTests.cs) · [ConfirmationFlow](../../tests/Bzs.Blazor.BrowserTests/ConfirmationFlowTests.cs) |
| [#159](https://github.com/Breezesea1/Bzs.Blazor/issues/159) [#160](https://github.com/Breezesea1/Bzs.Blazor/issues/160) | 73–83, 95–97 | Compare quality and fallback, export interactive effects and exercise a packaged reproduction | [GraphicsComparison](../../tests/Bzs.Blazor.BrowserTests/GraphicsComparisonTests.cs) · [InteractiveEffectsBrowser](../../tests/Bzs.Blazor.BrowserTests/InteractiveEffectsBrowserTests.cs) · [EffectsPackageSmoke](../../tests/Bzs.Blazor.BrowserTests/EffectsPackageSmokeTests.cs) · [GraphicsCost](../../tests/Bzs.Blazor.BrowserTests/GraphicsCostTests.cs) |
| [#161](https://github.com/Breezesea1/Bzs.Blazor/issues/161) | 10, 85 | Rebind an existing application and migrate its saved preferences without partial writes | [UpgradeView](../../tests/Bzs.Blazor.Tests/UpgradeViewTests.cs) · [UpgradePackage](../../tests/Bzs.Blazor.BrowserTests/UpgradePackageTests.cs) |

### P9 · Candidate verification

[Catalog and accessibility](catalog-inventory.md) · [Graphics](graphics-cost.md) · [Release checks](../../scripts/verify-release.ps1) · [Evidence checks](../../tests/ReleaseEvidence.Tests.ps1)

| Issues | User stories | Observable behaviour | Test sources |
| --- | --- | --- | --- |
| [#162](https://github.com/Breezesea1/Bzs.Blazor/issues/162) | 24, 32, 36, 86–88, 90, 98 | Inspect the two-host inventory, interaction, contrast, reflow and seven browser profiles | [CatalogInventory](../../tests/Bzs.Blazor.BrowserTests/CatalogInventoryTests.cs) · [BrowserMatrix](../../tests/Bzs.Blazor.BrowserTests/BrowserMatrixTests.cs) · [AccessibilityGate](../../tests/Bzs.Blazor.BrowserTests/AccessibilityGateTests.cs) · [DesignScale](../../tests/Bzs.Blazor.BrowserTests/DesignScaleTests.cs) · [CatalogAccessibility](../../tests/Bzs.Blazor.BrowserTests/CatalogAccessibilityTests.cs) · [GlassTreatment](../../tests/Bzs.Blazor.BrowserTests/GlassTreatmentTests.cs) |
| [#163](https://github.com/Breezesea1/Bzs.Blazor/issues/163) | 40, 84, 96, 98 | Compare moving, settled and motion-off samples. Release graphics on navigation | [GraphicsCost](../../tests/Bzs.Blazor.BrowserTests/GraphicsCostTests.cs) |
| [#164](https://github.com/Breezesea1/Bzs.Blazor/issues/164) | 1–2, 9, 93–94, 97, 99–100 | Validate both package combinations, source exports, failure paths, trimming and native AOT | [MaterialPackage](../../tests/Bzs.Blazor.BrowserTests/MaterialPackageTests.cs) · [EffectsPackageSmoke](../../tests/Bzs.Blazor.BrowserTests/EffectsPackageSmokeTests.cs) · [PublishedPackage](../../tests/Bzs.Blazor.BrowserTests/PublishedPackageTests.cs) |
| [#165](https://github.com/Breezesea1/Bzs.Blazor/issues/165) | 98–100 | Replay the scoped edit with glass on and off and reconcile the evidence against one input digest | [OpticalGridPackage](../../tests/Bzs.Blazor.BrowserTests/OpticalGridPackageTests.cs) · [ReleaseMetadata](../../tests/Bzs.Blazor.BrowserTests/ReleaseMetadataTests.cs) |
