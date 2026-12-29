# Bzs.Blazor.Effects

Install the same version of `Bzs.Blazor.Effects` and `Bzs.Blazor`. Register
`AddBzsBlazor()` and include the core and application stylesheets. Import
`Bzs.Blazor.Effects` where you use an effect.

```razor
@using Bzs.Blazor
@using Bzs.Blazor.Effects

<BzsHalo>
    <BzsSurface>
        <h2>Project overview</h2>
        <p>Review the current status.</p>
    </BzsSurface>
</BzsHalo>
```

The halo loads its packaged stylesheet when rendered. In an interactive render
mode it also loads a local module that tracks the pointer over the content.
Static SSR and reduced motion show a stationary halo. In forced colours, the
content uses its ordinary appearance.

Set `--bzs-halo-color` or `--bzs-halo-radius` on a containing element to override
the default theme colour or container radius.

## Local assets and fallbacks

The gallery, dock, pill navigation, fluid menu and page transition each request
their own isolated stylesheet when rendered. Interactive components load local
modules from `_content/Bzs.Blazor.Effects/`. Preserve that path when hosting
below a base URL. The package needs no external asset host.

Use `BzsEffect` for layered presets, `BzsEffectText` and `BzsEffectStatus`
for text and activity, and `BzsShaderSurface`, `BzsLensSurface`,
`BzsParticleSurface` or `BzsTextureScene` for graphical scenes. Supply
meaningful foreground content and a fallback for unavailable graphics.
The Effects Lab in the demo has runnable, editable examples and source.
