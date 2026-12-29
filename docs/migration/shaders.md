# Use WebGL Creative Effects

Add the optional `Bzs.Blazor.Effects` package and import `Bzs.Blazor.Effects` in Razor. The surface draws after the component becomes interactive. Static rendering already has the foreground and alternative content. Graphics modules resolve from the installed package when a surface is mounted.

```razor
<BzsShaderSurface FragmentShader="@Fragment" Color="#3664c2" SecondaryColor="#8edbd4"
                  Intensity="0.8" Speed="0.6" Quality="BzsEffectQuality.Medium">
    <FallbackContent><p>A still illustration or a plain panel can go here.</p></FallbackContent>
    <ChildContent>
        <BzsSurface Material="BzsMaterial.Solid">
            <label>Scene title <input name="scene-title" /></label>
        </BzsSurface>
    </ChildContent>
</BzsShaderSurface>

@code {
    private const string Fragment = """
        #version 300 es
        precision highp float;
        in vec2 v_uv;
        uniform float u_time;
        uniform float u_intensity;
        uniform vec3 u_color;
        uniform vec3 u_secondaryColor;
        out vec4 fragment;

        void main() {
            float band = 0.5 + 0.5 * sin(8.0 * v_uv.x + 4.0 * v_uv.y - u_time);
            fragment = vec4(mix(u_color, u_secondaryColor, band * u_intensity), 1.0);
        }
        """;
}
```

Use a WebGL 2 fragment shader with `#version 300 es`, a float precision declaration, and a `vec4` output at location zero. Supply trusted shader source as a component parameter. Declare any of the following inputs you use.

| GLSL declaration | Meaning |
| --- | --- |
| `in vec2 v_uv` | Normalized surface coordinates with the origin at the lower left. |
| `uniform vec2 u_resolution` | Drawing-buffer width and height in pixels after quality and device scaling. |
| `uniform vec2 u_pointer` | Last local pointer position, normalized with the origin at the lower left. Starts at the center. |
| `uniform float u_time` | Active rendering time in seconds, scaled by `Speed` in the range 0–4. |
| `uniform vec3 u_color` | `Color`, as normalized sRGB channels. Accepts `#RGB` or `#RRGGBB`. |
| `uniform vec3 u_secondaryColor` | `SecondaryColor`, in the same format. |
| `uniform float u_intensity` | `Intensity` in the range 0–1. |

The surface displays the compiler or linker diagnostic with the alternative content. Supply corrected source to the mounted component to resume drawing. An unavailable or lost WebGL context displays the alternative, and a restored context redraws the current parameters. System reduced motion, forced colors and the theme's motion-off setting show the alternative. `Animate="false"` pauses the clock and still allows redraws for size and parameter changes.

Keep labels, controls and other task content in `ChildContent`. Select a foreground material with enough contrast for the full range of shader colors. `FallbackContent` is available while the graphics are unavailable, so keep any essential controls in the foreground.

## Choose a built-in background

Set `Background` to `Gradient`, `Aurora`, `Beams`, `Waves`, `Grid`, `Noise`, or `Fluid`. Leaving `FragmentShader` empty selects the built-in background. The primary and secondary colors, intensity, speed, and animation controls apply to all presets. `Low`, `Medium`, and `High` quality change the drawing-buffer scale and frame budget. The surface stops requesting animation frames when paused, outside the viewport, or in a hidden tab.

`Fluid` adds dye and momentum near a pointer or touch on the scene. A local grid advects the dye and projects velocity onto an approximately divergence-free field. Quality changes the simulation density and pressure iterations. Resizing resamples the field, and frames stop after the disturbance settles. With `Animate="false"`, input still deposits dye while the fluid clock remains paused.

## Share a rendered background

Set a unique `CanvasId` to make the rendered background available to other local consumers. Core surfaces can reference it with `BzsOpticalSource.Canvas(id)`. The effect publishes a synchronous `bzs-optical-frame` event on the canvas after each successful draw. The rendering buffer retains its last frame for one-off updates and allows consumers to upload it on their next animation frame. The component owns the canvas and graphics resources. Consumers release their reference when the canvas is removed and can attach to a new source with the same ID.

## Map a texture onto a 3D scene

```razor
<BzsTextureScene TextureCanvasId="signal-canvas" RotationX="18" RotationY="@_yaw"
                 Quality="BzsEffectQuality.Medium">
    <FallbackContent><p>Texture preview unavailable.</p></FallbackContent>
    <ChildContent><button type="button" @onclick="() => _yaw += 30">Rotate view</button></ChildContent>
</BzsTextureScene>

@code {
    private double _yaw = 28;
}
```

`BzsTextureScene` draws a depth-tested perspective cube, with local pointer dragging enabled by `Interactive`. Bind rotations in degrees to ordinary controls to offer the same adjustment from the keyboard. Leave `TextureCanvasId` empty for the built-in animated texture. `Animate` controls that built-in texture's clock. For a supplied canvas, the application controls when it publishes a new frame.

Set `TextureCanvasId` to the ID of a local HTML canvas, such as the `CanvasId` of a shader surface. For a changing source, dispatch `new Event("bzs-optical-frame")` on the source after drawing. Keep its pixels readable through the next animation frame. A missing source, an absent frame, or recovery from a lost context displays the alternative. Swapping the source releases the previously uploaded texture and keeps the view rotation. The scene owns its mesh and uploaded texture. The author owns the source canvas.
