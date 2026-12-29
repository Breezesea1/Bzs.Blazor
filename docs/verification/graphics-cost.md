# Graphics cost and resource release

## Reproduce on the release candidate

Run from the root of an isolated checkout or copy of the candidate with the pinned .NET SDK and Playwright Chromium installed. The probe uses the existing Release Demo and a fresh Chromium browser context for each test. Leave `BZS_DEMO_BASE_URL` unset to have the test fixture launch the candidate Demo on loopback.

```powershell
$env:BZS_GRAPHICS_COST = '1'
dotnet test tests/Bzs.Blazor.BrowserTests -c Release --filter 'FullyQualifiedName~GraphicsCostTests' --logger 'console;verbosity=detailed'
```

To capture a Chrome DevTools trace, set `$env:BZS_GRAPHICS_COST_TRACE_DIR = Join-Path $PWD 'TestResults/graphics-cost'` before running the command. Open the resulting JSON in the DevTools Performance panel or a Chromium trace viewer and find `graphics-cost:*` marks. Draw marks identify the renderer by the same numeric ID as the test output. Compare timings from equivalent trace settings. Trace collection adds browser work.

The `graphics-cost sample`, `comparison`, `resources`, `heap` and `traffic` lines contain the per-window counters, paired Lab readings, resource snapshots and whole-journey traffic totals. The probe is skipped unless enabled. It requires no change to the catalog, runtime, packages or visual baselines.

## Method

| Scene | Workload |
| --- | --- |
| Material Lab | Light theme, Advanced glass, **Calibration stripes**. Wait for the striped source to finish painting. Send a trusted desktop pointer between **Cancel edits** and **Save draft** on a fixed path, targeting one move every 33 ms. Compare the moving window with a stationary pointer after 750 ms of settling. Repeat for five paired Smooth and Off runs, alternating their order. |
| Optical backgrounds | Use the 480 × 200 shared Canvas source and two Optical glass panels. Advance the source eight times from the keyboard per active window, then sample without advancing it. Repeat three times per invocation. Verify fallback and restoration when the browser exposes `WEBGL_lose_context`, then leave by catalog navigation. |
| Effects Lab, Graphics comparison | Wait for the separate Live preview to render, then stop it so its idle renderer state is reproducible. Compare the Waves-fed Liquid glass lens in Light theme at Medium and High, alternating order over five pairs. Keep the stage visible and use **Resample comparison** for each pair of browser and Lab readings. Remove and restore the shared source. |
| Effects Lab, repeated scene changes | Switch through Optical, Star field, Interactive fluid and 3D gallery in three High-quality cycles. Sample settled Fluid, moving Fluid and the same input with reduced motion. Select Beacon, force and restore Gallery context loss where supported, then navigate to Releases while the Gallery is active. Reenter the Effects Lab between cycles. |

Each window targets 2,500 ms. The first navigation and asset warmup occur before sampling. The probe observes `requestAnimationFrame` timestamps using the original browser API and separately counts requests made by the page. The observer itself keeps receiving callbacks during idle windows. A WebGL wrapper counts draw submissions and texture transfers. A single visual frame can submit more than one draw. The Light counter measures writes of its intensity CSS property, so several controls can contribute writes to the same update. Traffic counts Playwright HTTP request events and WebSocket frames separately without retaining message bodies.

Resource samples count live WebGL contexts, tracked graphics handles and drawing-buffer pixels. Contexts are tracked weakly to allow collection. A context loss invalidates its handles. Handle totals reflect application create and delete calls and exclude implicit driver objects. The probe also records Chromium renderer JS heap and DOM counters after a requested garbage collection outside timing windows. These are estimates of retained browser-side resources. Native GPU allocation and process residency require separate profiling.

## Candidate measurements

The [release candidate](redesign.md) used input SHA-256 `415291E45A2E910544AE21285C43AC51A1CDDF223799815A2A29BE89DF64E4A3`.
The local Release run used .NET SDK 10.0.302, Playwright 1.61.0 and
Chromium 149.0.7827.55, headless SwiftShader, 1440 × 1000 CSS px at DPR 1. The host ran Windows 11 Pro build 26300 on a Ryzen 9 5900X
with 24 logical CPUs and 64 GiB RAM. All three graphics tests passed.

The 45 marked windows lasted 2,510.2 [2,501.2–2,528.6] ms each. Tables give medians
and observed ranges when values differ after rounding. Counts are per window.
A separate pass over the Chromium trace matched application draw counts in all
45 windows and calculated the lens rate directly from its first and last draw
marks. The observer's callbacks are excluded from page requests.

### Interaction Light and shared optics

| Scene | Windows | Page fps | Page interval p95, ms | Pointer moves | Light writes | Page frame requests | Draws | Uploads |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Smooth, moving | 5 | 60.0 | 16.8 [16.7–16.8] | 76 | 220 [218–220] | 152 [151–153] | 0 | 0 |
| Smooth, settled | 5 | 60.0 | 16.7 | 0 | 0 | 0 | 0 | 0 |
| Off, moving | 5 | 60.0 | 16.7 [16.7–16.8] | 76 | 220 | 152 | 0 | 0 |
| Off, settled | 5 | 60.0 | 16.7 [16.7–16.8] | 0 | 0 | 0 | 0 | 0 |
| Optical, advancing | 3 | 60.0 | 16.7 [16.7–16.8] | 0 | 0 | 8 | 16 | 8 |
| Optical, idle | 3 | 60.0 | 16.8 [16.7–16.8] | 0 | 0 | 0 | 0 | 0 |

Pointer motion continued to drive immediate lighting with Motion Off. Across
all ten settled windows, Interaction Light made zero writes and the page
requested zero frames. Chromium still dispatched 152 [151–152] frame callbacks
to the observer per window, compared with 303 [302–305] total while moving.

A single core renderer uploaded each of eight source updates once and drew
both panels. The same scene made no uploads, draws or page frame requests
during any of the three idle windows. After a forced context loss the panels
remained usable with blur. Restoration reactivated optical rendering.

### Effects Lab comparison

| Quality | Pixels per canvas | Windows | Page fps | Page interval p95, ms | Lens draws/s in trace | Lens interval p95, ms | Lab draws/s | Largest paired difference, draws/s |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Medium | 736 × 414 px | 5 | 60.0 | 16.7 [16.7–16.8] | 30.01 [30.00–30.01] | 34.27 [34.17–34.42] | 30.0 | 0.01 |
| High | 1,288 × 725 px | 5 | 56.8 [55.2–59.2] | 33.3 [16.8–33.3] | 56.62 [55.25–59.13] | 21.65 [19.91–22.34] | 57.7 [54.0–59.8] | 1.25 |

The largest absolute difference between the trace and the browser draw
probe was 0.002 draws/s. The Lab measures the lens while its Waves source
draws separately. The Lab samples lasted 1,501–1,533 ms and rounded the
display to one decimal place. Its interval overlaps part of the longer
browser sample. A busy interval can have more weight in the shorter sample.
Medium gates the producer at 45 Hz, which can select every second callback
on a 60 Hz display. High processes 3.06 times the drawing-buffer pixels per
canvas and can submit more frequently. These measurements describe CPU-side
submissions under software rendering. GPU completion and actual presentation
latency require a separate profile.

### Interactive Fluid

| Scene | Windows | Page fps | Page interval p95, ms | Pointer moves | Light writes | Page frame requests | Draws | Uploads |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Settled | 3 | 60.0 | 16.7 [16.7–16.8] | 0 | 0 | 0 | 0 | 0 |
| Moving | 3 | 60.0 | 16.7 [16.7–16.8] | 76 | 0 | 227 | 150 | 150 |
| Moving, reduced motion | 3 | 60.0 | 16.7 [16.7–16.8] | 76 | 0 | 76 | 0 | 0 |

Settled and reduced-motion windows submitted no Fluid draws or transfers.
Pointer events may still schedule work in a reduced-motion window.

### Network and navigation

Traffic totals count all browser activity in each group of measured windows,
including the Interactive Auto connection. Initial loading, changes between
samples and navigation are outside these intervals.

| Window group | Windows | HTTP requests | New WebSockets | Sent frames | Received frames |
| --- | ---: | ---: | ---: | ---: | ---: |
| Material Lab | 20 | 0 | 0 | 0 | 3 |
| Core Optical | 6 | 0 | 0 | 1 | 1 |
| Waves and Liquid glass | 10 | 0 | 0 | 0 | 5 |
| Interactive Fluid | 9 | 0 | 0 | 0 | 2 |
| Total | 45 | 0 | 0 | 1 | 11 |

The counts do not follow the hundreds of pointer or draw events. The core
source is advanced explicitly by a keyboard action. The probe counts frames
on the socket without reading message bodies.

### Resources and disposal

The Effects rows include the stopped Live preview context. The two core
panels were measured in a separate browser context.

| State | Observations | WebGL contexts | Tracked handles | Drawing-buffer pixels |
| --- | ---: | ---: | ---: | ---: |
| Core Optical, two panels | 1 | 1 | 3 | 54,873 |
| Core Optical, forced loss | 1 | 0 | 0 | 0 |
| Core Optical, restored | 1 | 1 | 3 | 54,873 |
| After leaving Core Optical | 1 | 0 | 0 | 0 |
| High Liquid glass with Waves | 1 | 3 | 4 | 1,867,601 |
| Waves source withheld | 1 | 2 | 2 | 2 |
| Star field | 3 | 2 | 4 | 933,801 |
| Fluid, settled | 3 | 2 | 3 | 933,801 |
| Fluid, reduced motion | 3 | 2 | 3 | 2 |
| Gallery, forced loss | 3 | 1 | 1 | 1 |
| Gallery, restored | 3 | 2 | 5 | 933,801 |
| After leaving Effects | 3 | 0 | 0 | 0 |

The browser exposed `WEBGL_lose_context`. Each Gallery cycle retained
the Beacon selection through loss and recovery and kept **Next item**
focused on fallback. All three departures used enhanced navigation in the same
document. The probe saw zero live WebGL contexts, tracked handles and
drawing-buffer pixels after each departure and after leaving core Optical.

### JavaScript heap and DOM

| Cycle | Scene | JS heap used, MiB | Documents | DOM nodes | JS listeners |
| ---: | --- | ---: | ---: | ---: | ---: |
| 1 | Gallery | 5.62 | 3 | 2,309 | 159 |
| 1 | Releases | 5.61 | 3 | 2,357 | 84 |
| 2 | Gallery | 5.84 | 3 | 2,992 | 159 |
| 2 | Releases | 5.73 | 3 | 2,357 | 84 |
| 3 | Gallery | 5.96 | 3 | 2,992 | 159 |
| 3 | Releases | 5.86 | 3 | 2,357 | 84 |

After leaving the scene, the change in JS heap from cycle one to cycle
three was +0.25 MiB. Post-navigation counts were 2,357
nodes and 84 listeners. These readings include
the framework, application caches and probe records. They establish release
of the tracked graphics resources. Three cycles cannot distinguish longer-term
heap growth from warm-up or determine the cause of a heap change.

### Limits of this run

The release gate verifies source reuse, idle behavior, recovery and disposal.
These local timing and heap measurements apply to the browser, renderer,
resolution and workload above. Frame cadence on physical GPUs, battery use,
native GPU memory and longer sessions remain unmeasured. Browser and device
budgets would require comparable measurements on those targets. See the
[verification record](redesign.md) for browser coverage and visual approval.
