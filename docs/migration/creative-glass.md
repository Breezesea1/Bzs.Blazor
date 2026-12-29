# Creative glass and particles

Add `Bzs.Blazor.Effects` beside `Bzs.Blazor` and import `Bzs.Blazor.Effects`
where you use a Creative Effect. The graphics assets load from the package
when the component becomes interactive.

## Reuse a moving background

Give the producer canvas an ID and use `BzsOpticalSource.Canvas` in one
`BzsOpticalBackground` around the participating core surfaces. Core renders
all the panels in the scene using one graphics context, with each panel
sampling its own part of the background.

```razor
<div class="wave-scene">
    @if (showWaves)
    {
        <BzsShaderSurface CanvasId="wave-frame" Background="BzsShaderBackground.Waves"
                          class="wave-scene__source" />
    }
    <BzsThemeScope GlassQuality="BzsGlassQuality.Optical">
        <BzsOpticalBackground Source="@(showWaves ? Waves : null)" Class="wave-scene__background">
            <BzsSurface Level="BzsSurfaceLevel.Elevated">
                <label for="wave-draft">Draft</label>
                <BzsTextInput Id="wave-draft" @bind-Value="draft" />
            </BzsSurface>
            <BzsSurface Level="BzsSurfaceLevel.Floating">Review</BzsSurface>
        </BzsOpticalBackground>
    </BzsThemeScope>
</div>

@code {
    private static readonly BzsOpticalSource Waves = BzsOpticalSource.Canvas("wave-frame");
    private bool showWaves = true;
    private string? draft;
}
```

Position the producer within the same visible scene in your application
stylesheet so its drawing buffer has the same aspect ratio as the scene.

```css
.wave-scene {
    position: relative;
    isolation: isolate;
}

.wave-scene__background {
    min-block-size: 12rem;
}

.wave-scene__source {
    position: absolute;
    inset: 0;
    pointer-events: none;
}
```

The producer owns its canvas and releases its renderer when removed. It
dispatches `bzs-optical-frame` synchronously on the canvas after drawing.
For an author-owned canvas, publish this event after painting the current
frame, including on resize and context recovery. Synchronous publication
lets consumers copy a WebGL frame before the browser discards the drawing
buffer. Use a unique ID and keep the source in the same document.

Remove the producer or set `Source` to `null` to return to the supported core
material. Keep the controls mounted in the same scene so focus, edits and
validation survive. Mount a producer with the same ID to restore the effect.
Disposing the entire scene releases the shared core renderer. See the core
source contract in [Optical backgrounds in core](optics.md).

## Apply a creative lens

Use `BzsLensSurface` with the same producer ID to add a separate optical view.
`LiquidGlass`, `Lens`, `Dispersion`, `Reflection`, and `Metallic` select the
treatment. `Strength` ranges from zero to one. `LightX` increases from left
to right, and `LightY` increases from top to bottom. Both range from zero to
one.

```razor
<BzsLensSurface SourceCanvasId="wave-frame" Treatment="BzsLensTreatment.Dispersion"
                Strength="0.85" LightX="0.4" LightY="0.2" Animate="false">
    <FallbackContent><p>Still preview of the wave scene</p></FallbackContent>
    <ChildContent>
        <BzsSurface Material="BzsMaterial.Solid">Wave study</BzsSurface>
    </ChildContent>
</BzsLensSurface>
```

The lens owns its rendered view and uploaded texture. It follows source
frames even with `Animate="false"`, which pauses the lens's own clock. A
missing or lost source, forced colors, system reduced motion, and a Theme
Scope with `Motion="BzsMotion.Off"` show the alternative. The same
`ChildContent` remains available during these transitions. Use a foreground
surface with sufficient contrast against the brightest and darkest frames.

## Render ambient particles, stars or text

`BzsParticleSurface` selects a pattern through `Presentation`. `Particles`
drifts across the scene, `Stars` moves through a star field, and `Text` forms
a silhouette from a short line of text.

```razor
<BzsParticleSurface Presentation="BzsParticlePresentation.Text" Text="ORBIT"
                    Count="1400" Speed="0.6" Quality="BzsEffectQuality.High"
                    Color="#91e8f3" BackgroundColor="#10192b">
    <ChildContent>
        <BzsSurface Material="BzsMaterial.Solid">Mission log</BzsSurface>
    </ChildContent>
</BzsParticleSurface>
```

`Count` requests 32–4,000 particles. Low, Medium, and High quality cap the
count at 900, 1,800, and 4,000 respectively, and set the drawing resolution
and frame budget. The text silhouette uses the available glyph area, so a
short line may use fewer particles. `Speed` runs from zero to four. Set it
to zero or set `Animate="false"` to hold the frame while allowing parameter
and layout changes to redraw it.

The Text presentation includes the same words as ordinary accessible HTML.
They become visible when graphics or motion are unavailable or there is too
little space for a readable silhouette. `FallbackContent` can supply an
additional still image or description. Keep actions in `ChildContent` to
make them available in every presentation. Set `CanvasId` to share the
particle frame through the same canvas contract as `BzsShaderSurface`.
