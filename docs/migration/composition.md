# Compose Creative Effects around existing content

Install `Bzs.Blazor.Effects` alongside `Bzs.Blazor` and import `Bzs.Blazor.Effects`. A composition wraps existing controls and accepts an ordered, JSON-serializable preset. Each enabled kind can appear once.

```razor
@using Bzs.Blazor.Effects

<BzsEffect Preset="Entry" Sequence="_sequence" SequenceCompleted="OnEntryFinished">
    <BzsTextInput @bind-Value="_name" Label="Project name" />
    <BzsButton Click="Save">Save</BzsButton>
</BzsEffect>

@code {
    private string? _name;
    private int _sequence;
    private int _finishedSequence;

    private static readonly BzsEffectPreset Entry = new([
        new(BzsEffectKind.Halo) { Strength = 0.5 },
        new(BzsEffectKind.Fade) { DurationMs = 240 },
    ]);

    private void Save() => _sequence++;
    private void OnEntryFinished(int sequence) => _finishedSequence = sequence;
}
```

Use `BzsEffectPreset.HaloFade` for the built-in combination. To adjust a layer, replace its record with a new value. Remove the layer or set its `Enabled` property to false. Set `BzsEffect.Enabled` to false to turn off the full composition while keeping its controls mounted.

## Coordinate motion

`Fade`, `Slide`, `Scale`, `Spring`, `Stagger`, and `Morph` play concurrently. Set `DelayMs` to arrange the start of each layer. Mark the descendants that should participate in a stagger with `data-bzs-effect-item` and set `StaggerMs` for the interval between them. `Reverse` changes the entry direction and stagger order. Increment `Sequence` to replay the current timing. The resting state is the normal layout of the content.

`SequenceCompleted` reports the current sequence value when all of its timed layers finish. Replacing or removing a sequence, focusing its content, or disabling motion cancels the run and settles the content immediately. Browser reduced-motion preferences and the enclosing Theme Scope apply automatically.

## Treat text and activity

```razor
@using System.Globalization
@using Bzs.Blazor.Effects

<h2><BzsEffectText Text="资料已就绪" Treatment="BzsEffectTextTreatment.Reveal" /></h2>
<BzsEffectText Value="1234.50m" Format="N2" Culture='CultureInfo.GetCultureInfo("fr-FR")'
               Treatment="BzsEffectTextTreatment.Roll" />
<BzsEffectStatus State="BzsEffectStatusKind.VoiceActivity" Text="Voice activity detected"
                 Samples="VoiceFrame" />

@code {
    private static readonly double[] VoiceFrame = [0.1, -0.65, 0.4, 0.2];
}
```

Choose `Reveal`, `Disassemble`, `Type`, `Gradient`, `Blur`, or `Roll` for text. A formatted `Value` takes precedence over `Text` and uses the current culture unless you supply `Culture`. The complete text is available during static rendering and throughout the visual treatment.

Use `Thinking`, `Loading`, `VoiceActivity`, `Success`, or `Failure` for status. The same live region announces the current text across state changes. The optional voice samples affect the decorative waveform. Supply localized task-specific text for your status and put any recovery action alongside it.

## Add boundary and pointer treatments

Choose `TravelingBeam`, `LuminousEdge`, `GradientStroke`, `Pulse`, or `Spotlight` for the boundary. Set `--bzs-effect-radius`, `--bzs-effect-color`, `--bzs-effect-accent`, and `--bzs-effect-stroke-width` in your stylesheet to suit the surface. Keep semantic borders, focus, and validation cues on the controls themselves.

Choose `Attraction`, `Trail`, `Ripple`, `FollowingLight`, or `Tilt` for a pointer response. The ornaments respond independently of control activation and leave the controls in their original positions. Ripple runs after a completed pointer press. Mouse and pen can drive the continuous responses. `BzsHalo` remains available for a single pointer-following boundary.
