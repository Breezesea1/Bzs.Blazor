# Reuse a scene from the Effects Lab

Open **Effects Lab** at /labs/effects in the Demo Catalog. Choose a background,
theme, and render quality, then adjust the composition layers. **Stop preview**
pauses the scene and the measurement. **Motion** also accepts **Off**, and the
preview follows the operating system's reduced-motion preference.
Use the arrow keys to adjust a focused slider. Removing a layer returns
keyboard focus to **New layer**.

## Use the Razor export

1. Reference the matching version of Bzs.Blazor.Effects in the consumer.
   It brings in Bzs.Blazor as a dependency.
2. Load the core stylesheet from _content/Bzs.Blazor/bzs.blazor.css and the
   application's scoped stylesheet bundle. Effects components load their
   modules and the effect stylesheet from the application's local static assets.
3. Copy the Razor from **Source and export** into a component rendered with the
   app's interactive render mode. Change the canvas ID if several copies share
   a document. The generated component uses the package's own theme scope,
   shader surface, composition, text, and status components.

The static background and ordinary foreground remain visible during prerender,
when WebGL is unavailable, and when motion is off. The lab and generated component
use the same shader, quality, theme, layer order and parameters. The lab adds an
editor, a sampling display, and its own stage spacing.

## Store or import the configuration

The lab exports a UTF-8 JSON object. Version 1 uses the following fields.

| Field | Accepted value |
| --- | --- |
| version | Integer 1 |
| background | Gradient, Aurora, Beams, Waves, Grid, or Noise |
| quality | Low, Medium, or High |
| intensity | Number from 0 to 1 |
| mode | Light, Dark, or System |
| motion | Smooth or Off |
| running | Boolean controlling whether the preview runs |
| text | Reveal, Disassemble, Type, Gradient, Blur, or Roll |
| status | Thinking, Loading, Success, or Failure |
| layers | Ordered array of layer objects |

Each layer requires kind, enabled, strength, durationMs, delayMs, and staggerMs.
Use a case-sensitive BzsEffectKind name for kind, a boolean for enabled,
0 through 1 for strength, and integer milliseconds from 0 through 60,000 for
the timing values. Each kind can appear once, including disabled layers. An
empty array shows the foreground without composition layers.

The lab reports unsupported versions, unreadable documents, and unsupported
settings. A rejected import preserves the last accepted scene and both
copyable exports. Version 1 supports documents of up to 16,384 characters
and uses the lab's built-in scenes.

## Interpret the reading

The lab counts bzs-optical-frame events from the preview canvas. It divides
the number of intervals between shader draw submissions by the elapsed browser
time over a window of at least 1.5 seconds. The display includes mean draw
cadence in frames/s, mean interval in ms/frame, the observed window in ms,
and the WebGL drawing buffer dimensions.

Graphics quality sets both the backing resolution and a target draw interval.
The displayed cadence includes scheduling and throttling. Use a browser
profiler to measure CPU work and GPU execution separately. A scene change
and **Measure again** each start a fresh window. A stopped, offscreen,
motion-off, or unsupported preview shows its state in place of a reading.

In a local Release run, Playwright recorded Chromium 149.0.7827.55 on
Windows 11 Pro build 26300, an AMD Ryzen 9 5900X, and ANGLE SwiftShader.
The viewport was 1440 × 1000 at device pixel ratio 1. The Waves scene ran
three alternating samples at each quality with browser tracing enabled.

| Quality | Buffer | Lab draw rate | Chromium timing marks |
| --- | --- | --- | --- |
| Low | 457 × 216 px | 23.6, 26.6, 25.9 frames/s | 23.54, 26.62, 25.92 frames/s |
| High | 1,066 × 504 px | 29.2, 32.3, 31.8 frames/s | 29.20, 32.28, 31.78 frames/s |

Draw marks and lab readings differed by at most 0.06 frames/s over the
recorded windows of 1,502 to 1,570 ms. The within-quality spread was about
3 frames/s. This observation belongs to the traced browser and software
renderer on that machine. Quality changes the scheduling target as well as
the buffer size.

## Transition between destinations

Keep BzsPageTransition around the content that represents the accepted
destination. Pass a new Destination key when the router commits new content.
The component can focus a descendant identified by FocusSelector. For a
heading, set tabindex="-1" so it can receive that focus. Let the router handle
focus when the wrapper has no FocusSelector.

Kind selects Fade, Ripple, Distortion, Pixelation, or Shape. CSS feature
support determines whether the lens and shape treatments can run. On older
browsers the component can dissolve the tint, and when animation is unavailable
the committed destination is shown immediately. Enabled, the enclosing theme,
and the user's reduced-motion preference control motion independently of
focus. A subsequent destination cancels the current animation. Use
--bzs-transition-color to set the treatment tint in a scoped stylesheet.

## Release verification

The Catalog's EffectsExport.VerificationRazor() generates a dark high-quality
Waves scene with intensity 0.45, typed text, a thinking status, a 0.35 halo,
a 520 ms fade with an 80 ms delay, and a 0.6 luminous edge.
EffectsExport.VerificationJson() produces the matching version 1 document.
Release verification can place the generated Razor in a temporary app
referencing the freshly packed combined package. Import the paired JSON into
the lab and compare the resulting foreground, shader and motion-off fallback.
