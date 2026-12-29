# Demo Catalog inventory verification

This gate covers #152 and the complete Chromium inventory portion of #162. The
server host uses its default root. The standalone WebAssembly fixture publishes
the catalog and serves it under `/Bzs.Blazor/`. Each host gets an explicit
`zh-Hans` and `en-US` journey.

| Inventory | Server | Standalone WebAssembly |
| --- | ---: | ---: |
| Component references, including the dedicated Icon workbench | 106 | 106 |
| Destinations in the catalog navigation, including Icon | 31 | 28 |
| Distinct destinations | 136 | 133 |

The component index is compared with the public components in the core and
Effects assemblies. The test checks that each component appears once and links
to its dedicated destination. The navigation inventory includes the overview,
nine component groups, five guides, seven scenarios, both labs, the component
index, Icon, releases and the host's available runtime pages. The three
server-only runtime links must be absent from standalone navigation and open
its unavailable-route page when requested directly.

Each destination is opened from a URL supplied by `DemoDestinationUrls` and
followed by clicking its rendered catalog or index link. Both paths check the
document language, base URL and destination heading. The reference journeys
check the API guidance and source and related link targets, then use the
localized preview controls and compare the rendered behavior and copied Razor.
Icon uses its glyph and size controls. Links to the source repository are
checked against the corresponding local component folder.

The full-page audit uses `RunCatalogAxeAsync`, including on the server's strict
CSP responses. A serious or critical finding fails the gate. The browser
observer captures unexpected console, page and request errors. The journeys
wait for the relevant readiness controls and outstanding `_framework` requests
before leaving the page. A canceled or failed framework download fails the
gate.

## Run

Run from the repository root with the pinned .NET SDK and the Playwright
Chromium installation used by the existing browser suite.

```powershell
$env:BROWSER = 'chromium'
dotnet build tests/Bzs.Blazor.BrowserTests -c Release
dotnet test tests/Bzs.Blazor.BrowserTests -c Release --no-build `
  --filter 'FullyQualifiedName~CatalogInventory' `
  --logger 'trx;LogFileName=catalog-inventory.trx'
```

The same entry point can run in an isolated working copy. It reuses the server
and published WebAssembly fixture collections. Each reference journey covers
one of four batches, so a failed route identifies the affected host, locale,
batch and destination. Failed journeys retain browser evidence under
`TestResults/browser-gates`.

On the earlier isolated Windows run, a cold standalone publish exceeded the fixture's
90-second startup limit. A local Release publish warmed the build cache. The
final isolated reruns used a 240-second publish timeout in the disposable
fixture.

```powershell
dotnet publish samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.WebAssembly -c Release `
  --no-restore -o TestResults/inventory-publish-warm
```

## Earlier integration checks

The Release browser test project built with .NET SDK 10.0.302. The focused
inventory, route-ownership and destination-link unit run passed 19 tests. The
existing reference-journey smoke run passed three browser tests.

For the red check, the disposable fixture omitted the `BzsButton` entry from the
component index. Both server locales failed on that missing link. The normal
catalog source was restored before building the clean verification outputs.

The first full-page Chromium audits found two accessibility failures on both
hosts. The English Overview install snippet triggered the serious
`scrollable-region-focusable` rule. Tabs triggered the critical
`aria-valid-attr-value` rule in both languages. Axe identified the command
trigger by its `aria-keyshortcuts="Control+K Meta+K"` selector. The trigger's
`aria-controls` pointed to a dialog that was absent while closed. The same run
found that Forms, Productivity and the runtime workbenches served English
headings at their Chinese URLs.

On the standalone Navigation drawer reference, the example changed to open
state but drew a zero-height panel. The close button failed a viewport hit
test. The gate exercises the visible panel, a backdrop click with closing
disabled, the actual close button, and the archived-project state. A direct
Chromium probe against the repaired standalone publish measured a 272 px-high
frame and passed the controls in both languages. That interim build linked
the Command palette trigger only while the dialog was open. The candidate now
keeps the ID relationship stable across open and closed states.

The repaired example also exposed a Catalog shell regression on the server.
The trace showed that the inner backdrop click changed the outer drawer's
`data-bzs-open` from `true` to `false`. The gate checks that the Catalog
navigation stays available after this click, after closing the example drawer,
and after choosing Archived projects. The run detected the regression in both
languages. After the Catalog shell's backdrop handler was scoped to its own
drawer, a focused Chromium server probe passed the backdrop click, both
dismissals and navigation back to the index in both languages.

All 24 Chromium inventory cases passed across the repaired runs. Each host and
locale passed the index check, the catalog navigation sweep, and all four
reference batches. The passing runs reported no serious or critical axe
violations, unexpected browser errors, or failed framework downloads.

| Report | Result |
| --- | --- |
| `catalog-inventory-repaired.trx` | 14 passed. The two server batch 1 failures reproduced the Catalog shell regression before its fix. |
| `catalog-inventory-repaired-complement.trx` | Eight passed. Reference batches 2 and 3 included App shell with the updated preview CSS. |
| `catalog-inventory-shell-ownership.trx` | Ten passed. All four batch 1 cases and all four shell navigation sweeps passed after the backdrop ownership fix. The existing viewport and mobile navigation smoke tests also passed. |

The representative multi-engine, mobile, touch, RTL, reflow, forced-colors
and composited contrast evidence belongs to the broader #162 verification.

## Candidate inspection

The [candidate record](redesign.md) identifies the Release inputs. The observations
below use the same working tree and the development server on loopback. The
interaction checks used Playwright input. The visual checks were a review of
rendered screenshots.

### Dialogs, keyboard and forced colours

A closed responsive navigation drawer previously painted a 75% opaque scrim over
the page in forced colours. The browser reported black text and a transparent
heading background even while the light-mode screenshot measured just 1.84 to 1.
The dark-mode sample measured 2.03 to 1. Restricting the forced-colour scrim to
an open drawer restored the heading in both schemes.

[DesignScaleTests](../../tests/Bzs.Blazor.BrowserTests/DesignScaleTests.cs) samples
the lightest and darkest pixels in the actual heading at 390 × 844 after the page
becomes interactive and again after Escape closes the drawer. The companion
samples hide glyphs temporarily and compare their computed ink with the painted
background underneath. The two measurements catch different failures.

[ConfirmationFlowTests](../../tests/Bzs.Blazor.BrowserTests/ConfirmationFlowTests.cs)
and [OpticalEditBrowserTests](../../tests/Bzs.Blazor.BrowserTests/OpticalEditBrowserTests.cs)
cover focus before activation. Focusing the panel still moves focus to the safe
default. A status control already focused by the user retains focus. In either
case closing the panel returns to the original button.

| Optical grid edit | Inspection |
| --- | --- |
| 1,440 × 960, light | Reordered Note, selected record 2048 and opened the scoped editor using Enter. |
| 640 × 960, dark, solid, reduced motion | Repeated the same edit with glass disabled. Verified the validation message and the space between Status and the actions. |
| 390 × 844, forced colours | Inspected the field focus ring, selected text, wrapped actions, restored focus and the unobscured grid after dismissal. |

In all three runs, the keyboard chose Approved. An invalid note remained selected
at offsets 1–2 when Alt+L removed the source. Correcting it to `Lens aligned`
produced one accepted save. The selected row showed the new status and note,
and focus returned to **Edit record 2048**. The measured gap below Status was
approximately 12 CSS px in each case. The narrow grid scrolls horizontally
inside its own viewport.

A separate review covered Material Lab and Effects Lab in both languages at
390, 640 and 1,440 CSS px, including the patterned sample, a dark invalid draft,
the running measurement and a reduced-motion preview. Across 13 captured states
the document width matched the viewport. No unexpected page errors, failed
HTTP responses or console errors were observed during these interactions.

### Reconnection

A separate loopback check opened the interactive landing page at 390 × 830,
typed a draft, closed the active WebSocket and held the next negotiation until
the dialog appeared. All six Chromium, Firefox and WebKit sessions, in
`zh-Hans` and `en-US`, showed the localized message, retried and hid the
dialog after a new socket connected. The input retained its draft.
The response kept `style-src 'self'`. No style policy violations were recorded.

### Catalog navigation and contrast

The current local build passed 12 server and
12 standalone inventory cases. The two hosts
exercised the component directory and navigation in both languages.
The automated axe checks reject serious and critical findings in the states
that are scanned. Thresholds for essential cues and ordinary text also apply
when both the fill and its background are translucent.

| Chromium measurements | Samples | Lowest ratio | Required minimum |
| --- | ---: | ---: | ---: |
| Text against the painted surface | 18 | 5.328 | 4.5 |
| Control edges against the adjacent surface | 8 | 4.202 | 3 |
| Mobile heading in forced colours | 4 | 21.000 | 4.5 |

### Component previews and edges

The local review includes 106 Chinese Blazor previews in both
schemes, for a total of 212 screenshots. The preview group was captured at
its rendered size in Chromium at a 1440px viewport. All requested schemes
matched the active preview and the document fit the viewport in each case.
The source audit found 36 examples containing an explicit optical
background. An overlay example can keep the actual glass panel closed until
the user activates it. The review labels the source separately from the
visible control. A dedicated link opens the original file for closer inspection.

The **Compare glass** controls in the live catalog were also exercised in both
schemes at 1440 × 960. Each of the 36 examples has three extra crops per
scheme. Together these are 216 images. The settings affect only the preview.
They leave the user's draft, the copied component snippet and the page theme
alone. The tooltip, drawer, menu, menu item, popover and icon button start
with fine stripes to show the effect over a small area or away from the
brightest part of the ribbon.
The dedicated optical example supplies its own image.

Each visit captured the defaults (18px blur, 10px refraction), disabled just
blur, disabled just refraction, then restored both. Overlays were reopened
at the same position. A pixel counts if one or more of the 8-bit RGB channels
changed by at least three levels. The measurements used each active surface's
bounding box. The review page shows counts for the wider crop around the
whole example, which may contain multiple surfaces.

All 78 surface measurements across the two schemes responded to both
changes. The median share of changed pixels was 11.4% for blur and
9.6% for refraction. All boxes stayed in place and every restored
crop matched the default pixel for pixel. These figures describe this artwork
and viewport. A smoother or less detailed image can show a smaller change.

| Dark example | Pixels sampled | Blur off | Refraction off | Restored |
| --- | ---: | ---: | ---: | ---: |
| `text-input` | 13,824 | 1,418 | 1,309 | 0 |
| `effect-card` | 60,288 | 6,202 | 2,380 | 0 |
| `tooltip` | 4,032 | 1,912 | 892 | 0 |
| `drawer` | 368,640 | 45,392 | 2,478 | 0 |
| `navigation-drawer` | 69,632 | 8,796 | 2,156 | 0 |
| `pill-navigation` | 2,240 | 185 | 241 | 0 |
| `task-status` | 1,872 | 125 | 329 | 0 |

The same four observations per preview ran in Firefox and WebKit as well.
For each engine, 36 examples in two schemes produced 288 crops. Multiple
editors in some previews bring the number of measured surfaces to 78.
The values below use the three-level threshold inside each control, with
the median taken over surfaces. The last column is the maximum absolute
channel difference after restoring both settings. None of the measured
bounding boxes moved between settings.

| Engine | Surfaces | Blur off | Refraction off | Restored maximum |
| --- | ---: | ---: | ---: | ---: |
| Chromium | 78 | 11.4% | 9.6% | 0 |
| Firefox | 78 | 11.2% | 9.6% | 0 |
| WebKit | 78 | 11.5% | 9.6% | 0 |

The first Firefox run interrupted a background WebAssembly download on a
full-page navigation from the app bar. Waiting for outstanding framework
requests to finish before the next navigation eliminated the download
errors on the repeated run. The figures above use the completed visits.

Scanning all 212 full previews flagged strong edges on eight examples.
The remaining cues identify the checkbox, colour swatch, drop target,
empty region, explicit Outline action, current page, progress indicator
and inset toggle. This scan checks computed styles at rest. Keyboard
focus, errors and forced-colour boundaries are reviewed separately.

For the DataGrid search field, filter editor and CSV scope selector, the
visible lower edge measured 4.05–11.29 against the adjacent
fill in 12 captures. Samples cover the central half of the edge at rest and
with focus in the two schemes. The visible line locates the control without
drawing the same line on the other three sides.

The action review retained explicit Outline buttons, focus and error feedback,
the extent of the progress track, drop targets and empty regions. Internal
secondary actions use a raised fill. A current pill has an underline as well
as a distinct fill. The navigation target retained its 40px minimum in the
default test environment. Five issues raised in a separate review of the
card and editor changes were reproduced locally before correction.

[Installed layout tests](../../tests/Bzs.Blazor.BrowserTests/MaterialPackageTests.Layout.cs)
exercise six cases per engine using the installed core package. A second
card no longer receives a click through a modal while its script is loading.
A fixed toast keeps a 16px viewport inset while the page scrolls. A card
can acquire and release sticky positioning. An absolutely positioned tag
entry keeps its coordinates and draft. Fixed-width and right-to-left
percentage selects retain the indicator inside their hit target and support
keyboard selection in forced colours. The three Chromium, Firefox and
WebKit runs add 18 supplemental executions, including a repeat of the
Chromium cases in the core package tests.

New server applications installed each package combination using a separate
empty NuGet cache. Installed archive hashes matched the release archives.
Their interactive forms saved the trimmed name, and only the combined
application loaded Effects resources. The combined application exercised
pill navigation with eight states per browser including disabled actions,
a 320px viewport, motion off, forced colours and return to glass.
The first CSS request returned 200 in every engine. Chromium and WebKit
also reported a 304 on revalidation. Repeating the navigation check with
caching disabled gave five 200 responses across the three engines. Each
494-byte response matched the component stylesheet in the Effects archive.

### Optical measurements

[OpticalRefractionTests](../../tests/Bzs.Blazor.BrowserTests/OpticalRefractionTests.cs)
uses the calibration stripes in the Material Lab. Each detail value is the
range of the red channel across a clear band of pixels on a 0–255 scale.
Displacement compares the nearest matching position of the pattern with
the same image at zero refraction. The checks leave an edit in progress.
They also require the centre to move by at most one pixel.

| Engine | Centre at 0px blur | Centre at 24px | Rim at 24px | Chroma at 135% → 0% | Rim shift at 10px → 20px |
| --- | ---: | ---: | ---: | ---: | ---: |
| Chromium | 63 | 22 | 93 | 30.0 → 2.0 | 3px → 6px |
| Firefox | 63 | 24 | 92 | 30.8 → 2.0 | 3px → 5px |
| WebKit | 63 | 22 | 93 | 30.0 → 2.0 | 3px → 6px |

[OpticalFieldTests](../../tests/Bzs.Blazor.BrowserTests/OpticalFieldTests.cs)
loads the real component preview with a known image and disables both
spellings of the native CSS backdrop filter. This isolates the renderer.
The detail columns span text, password, number, multiline, autocomplete,
date, tag and cascader fields. Each engine also measured a card separately.
Refraction uses a slanted pattern under the text field at 0 and 10px.
Each shift is the absolute displacement in CSS pixels.

| Engine | Detail at 0px blur | At rest | Editing | Rim shift | Centre shift |
| --- | ---: | ---: | ---: | ---: | ---: |
| Chromium | 53–54 | 14–16 | 0 | 4px | 0px |
| Firefox | 53 | 13–16 | 0 | 4px | 0px |
| WebKit | 52–54 | 14–16 | 0 | 4px | 0px |

With the native filter disabled, the card detail fell from
71 to 19–20 across the engines.

A half-opacity image should retain about half of the opaque stripe
contrast. In Firefox the original direct image upload produced 14 levels
against 52 on the opaque source. Using a single 2D copy before upload
preserves the image opacity. The test accepts 43–57% of the opaque response.

The four small actions below were captured before opening the settings.
Their columns count pixels changed with blur off, refraction off and
both restored, in that order. Here a channel must change by at least
eight levels to count. Each change must exceed the repeat by over 40 pixels.

| Engine | Half / opaque detail | Icon button | Menu | Menu item | Popover |
| --- | ---: | ---: | ---: | ---: | ---: |
| Chromium | 28 / 53 | 143 / 187 / 0 | 240 / 358 / 0 | 183 / 360 / 0 | 286 / 484 / 0 |
| Firefox | 27 / 52 | 139 / 188 / 0 | 249 / 358 / 0 | 193 / 364 / 0 | 300 / 484 / 0 |
| WebKit | 27 / 52 | 143 / 189 / 0 | 251 / 357 / 0 | 181 / 361 / 0 | 294 / 490 / 0 |

The six previews that start with fine stripes also fit at 390px and 1440px
in both schemes. Across 24 Chromium observations there was no
horizontal overflow. The lowest contrast among 12 sampled labels
was 5.322 against the rendered background.

The supplementary layout probe visited six component pages per engine,
including MaskedInput and TimeInput, and sampled 39 states per engine
for a total of 117 observations.
It exercised RTL, textarea resizing, the password reveal affordance,
translation and scaling, hiding and restoration, read-only and disabled
states, editing, context loss and recovery. One WebGL context served each
scene. The largest difference between a native editor and its backing across
position and size was 0.2 CSS px. Rotation and clipping used the CSS path.
A separate 36-image review covered the same six Chinese examples at rest,
while editing and with glass off in light and dark themes.

The first field layout sweep reported a Firefox framework download error
across full-page navigations. After waiting for outstanding framework
requests to finish before the next navigation, all three engines completed
without download or page errors. The normal inventory tests retain their
own failed-request checks.

### Native blur without an optical source

[GlassTreatmentTests](../../tests/Bzs.Blazor.BrowserTests/GlassTreatmentTests.cs)
also places an independent field over a striped page background without an
explicit source. Below are results for the same 63 selected cases per engine.
The Chromium cases belong to the normal suite. The Firefox and WebKit runs
extend the seven required profiles and are reported separately.

| Browser | Passed | Failed | Detail at 0px → 18px → editing |
| --- | ---: | ---: | ---: |
| Chromium | 63 | 0 | 53 → 4 → 0 |
| Firefox | 62 | 1 | 53 → 53 → 0 |
| WebKit | 62 | 1 | 53 → 53 → 0 |

Both failures were `AStandaloneFieldBlursVisibleDetailBeforeAnEdit`.
The computed filter was present. The static Firefox and WebKit screenshots
still showed unsoftened detail. The original pixel test, its thresholds and
the per-engine failures are retained.

A separate probe sampled the actual X11 output in an isolated virtual display
on Ubuntu 24.04. It compared a plain striped rectangle, the same rectangle
with an 18px CSS backdrop filter, and the work email field on the Forms page.
The probe took the median red-channel range over five central rows. Firefox
showed 191 → 1 in the control rectangles and 53 → 3 → 0 for the
field. This distinguishes a Firefox screenshot limitation from missing blur
on the displayed page. WebKit showed 191 → 191 and 53 → 53 → 0.
Forcing compositing and disabling the DMA-BUF renderer still gave 53 → 53 → 0
for the WebKit field. Native backdrop blur remains unverified on Safari and
absent in this WebKit setup. The explicit optical source passed in all three.
The library uses CSS over ordinary page content and samples only an explicit
source for GPU refraction.

### Interaction and release checks

The supplemental landing checks covered keyboard and pointer movement,
Chromium touch emulation, forced colours and reduced transparency, plus
the default and WebGL-disabled routes in Chromium, Firefox and WebKit.
All nine retained the usable controls and the viewport width. They are
browser profiles on a local machine.

The reference pages retain keyboard focus when interactive startup replaces
a link. The catalog index keeps all component links available while waiting
for activation and enables its search and group filters when it can apply
them. A separate probe covered 30 combinations of engine, language
and timing, including delayed server negotiation. Navigation worked before,
across and after activation. Moving elsewhere or blurring the original link
kept focus away from its replacement.

Five additional Firefox runs exercised language reloads, including three
that went on to search the directory and activate a button with the keyboard.
The new language dispatcher lets the radio event finish before the old
document closes its server connection. No uncaught errors or late errors
were observed. The [directory tests](../../tests/Bzs.Blazor.BrowserTests/ReferenceJourneyTests.cs)
also cover the links available before interactivity.

A separate check used the live preview controls in nine scenarios per engine,
in Chinese and English, at widths from 320px to 1440px. It used a second
request to read all policy headers for each URL. The responses specified
`style-src 'self'`. Across the 27 visits the pages reported no policy
violations, failed framework requests or viewport overflow. These counts
exclude runs that injected accessibility scanning tools into the document.
The [optical tests](../../tests/Bzs.Blazor.BrowserTests/OpticalRefractionTests.cs)
exercise the controls, user data and rendered changes.

For the virtual provider test, the previous local result was idle and
already contained the first record. The test now waits for the action
unique to provider mode and the total row count, including the header,
before requesting a failing window. Earlier stress checks held outgoing
server messages during the switch. Waiting for the remote window preserved
the 220,000px scroll offset and the visible 5,000th record on retry in three
runs per engine. The old sequence could set the scroll position while the
content height still equalled the 264px viewport.

Two timing regressions were reproduced by delaying interactive startup or
the dialog module. The grouped DataGrid now exposes readable totals before
activation and enables its collapse action only when it can handle the key.
The notification opener handles Escape while focus is still on it. The
tests also check the next opening and focus return after activation.

The package upgrade test samples all four straight sides of the focused
archive action. Each side must show the two-pixel focus ring, two pixels
of separation and the one-pixel error-coloured outline. The scope keeps
an explicit outline distinct from the decorative reflection.

### Screenshot comparison

The baseline comparison on the Windows host and both local Ubuntu runs reported
11 differences out of 11. All stored baseline hashes were unchanged. The Linux
environment was Ubuntu 24.04 under WSL with the repository font configuration,
Liberation, Noto core, Noto CJK and Playwright Chromium. It is an advisory
environment under [ADR 0029](../adr/0029-own-visual-baselines-on-ci-linux-with-pinned-fonts.md).

The screenshot test waits for the new browser context's unread announcement
to appear before capture. The two local Ubuntu runs produced identical bytes
for 11 of 11 candidate images. The largest repeat channel delta was
0. All repeated captures were inside the 0.5% tolerance.
The following results compare the second capture with the stored baseline.
A pixel counts when any RGBA channel differs by more than 8.

| Baseline image | Different pixels | Share | Largest channel delta |
| --- | ---: | ---: | ---: |
| `landing-zh-hans-light-desktop.png` | 683,727 / 1,296,000 | 52.76% | 232 |
| `landing-zh-hans-dark-desktop.png` | 1,201,931 / 1,296,000 | 92.74% | 253 |
| `landing-en-us-light-desktop.png` | 674,159 / 1,296,000 | 52.02% | 242 |
| `landing-en-us-dark-desktop.png` | 1,199,348 / 1,296,000 | 92.54% | 246 |
| `foundation-light-desktop.png` | 996,877 / 1,296,000 | 76.92% | 232 |
| `foundation-dark-desktop.png` | 601,667 / 1,296,000 | 46.42% | 244 |
| `forms-calendar-light-desktop.png` | 824,016 / 1,296,000 | 63.58% | 232 |
| `forms-select-panel-light-desktop.png` | 849,066 / 1,296,000 | 65.51% | 232 |
| `productivity-light-desktop.png` | 1,026,694 / 1,296,000 | 79.22% | 235 |
| `auto-dark-mobile.png` | 168,144 / 329,160 | 51.08% | 242 |
| `tabs-light-mobile.png` | 312,455 / 329,160 | 94.92% | 231 |

The local review includes the two form panels, both foundation schemes, all
four landing variants, the productivity view, the Auto page and the mobile
tabs. Local consistency does not approve the visual changes. The pinned-font
Ubuntu CI run and any approved refresh remain separate.

### Limits

The tests use automated input and browser emulation. Screen-reader sessions,
physical touch devices, manual keyboard-only user testing and hardware GPU
measurements remain outside this evidence. The contact-sheet review and
sampled contrast measurements cover the states described above. They cannot
establish the accessibility of every application or consumer-supplied theme.
