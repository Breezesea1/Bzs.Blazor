# Optical backgrounds in core

Place the participating surfaces inside `BzsOpticalBackground` and opt into
`BzsGlassQuality.Optical` on their enclosing theme scope. Elevated, Floating
and Modal surfaces participate, along with dialogs, drawers, navigation bars
and anchored overlays rendered in the scene. A service overlay should use a
host inside the intended scene. A nested Optical Background supplies its own
source.

```razor
<BzsThemeScope GlassQuality="BzsGlassQuality.Optical">
    <BzsOpticalBackground Source="@background">
        <BzsSurface Level="BzsSurfaceLevel.Elevated">
            <label for="draft">Draft</label>
            <BzsTextInput Id="draft" @bind-Value="draft" />
        </BzsSurface>
    </BzsOpticalBackground>
</BzsThemeScope>

@code {
    private BzsOpticalSource? background = BzsOpticalSource.Image("images/pattern.png");
    private string? draft;
}
```

Use `BzsOpticalSource.Image(url)` for an image served by the application or a
server that permits anonymous CORS, and `BzsOpticalSource.Gradient(startColor,
endColor)` for a diagonal gradient between two CSS colors. The source fills
the scene rectangle. The renderer uses a 2D copy for image uploads so
a translucent image contributes its opacity once. The uploaded texture
is limited to 2048 pixels along its longer edge. An overlay that extends
beyond the scene samples the nearest edge of that source.

To share a 2D canvas or a WebGL scene, pass `BzsOpticalSource.Canvas(elementId)`
with the ID of the author-owned HTML canvas in the same document. Dispatch
`bzs-optical-frame` on that canvas from the same callback that finishes drawing.
For WebGL, this lets core capture the current frame before the browser can
discard the drawing buffer. After a producer context is restored, draw and
dispatch again.

```js
canvas.dispatchEvent(new CustomEvent('bzs-optical-frame'));
```

The scene uploads the latest frame to one WebGL renderer for all participating
surfaces. It redraws in response to source, layout and appearance changes.
An idle producer can stop sending events. The default refraction setting is
10 CSS pixels. Use `BzsGlassSettings.Refraction` (0 through 64) in a theme
or set `--bzs-glass-refraction` from `0px` to `64px` on a subtree. The bevel caps the displacement at 40% of the shorter side
and tapers it to zero in the centre. Reflection increases at grazing angles.
The same pass softens and saturates the source, leaving the foreground
text and interaction targets in the DOM.

An elevated card, a standalone secondary or outline button and a selector
trigger can participate directly. Controls inside a participating card or
panel use the same filtered image. An inset panel and dense table rows keep
a stable fill. Use an independent optical background for a new sampling layer.

For an idle editable field, the renderer places the filtered image behind
the native input, textarea or cascader select. Date pickers, autocomplete
and tag entries also use this treatment. The calendar and clear buttons
stay clickable. A focused field gets an opaque editing surface, and the
field keeps its value, selection and focus through a source change.
Read-only and disabled fields retain their own fill. Use an axis-aligned
field for optical rendering. Rotation, clipping and absolute, fixed or
sticky positioning of the editor fall back to CSS so focus changes do
not change its containing block.

A card can switch between normal flow and sticky positioning without
recreating the scene. A glass ancestor temporarily releases its filter
and optical layer while it contains a viewport-fixed toast or a dialog
that has not yet entered the browser top layer. The treatment returns
automatically when the overlay no longer needs that space.

Replace `Source` in place to keep the same controls, or set it to `null` to
relinquish the background. A missing source or unavailable renderer uses the
supported Advanced glass treatment or the solid appearance. On ordinary
page content, blur depends on the browser compositor painting `backdrop-filter`.
A browser can report support even when the filter is absent from its screenshot.
To verify optical behaviour, choose **Calibration stripes** in the Material Lab
and compare the rim and centre at different blur and refraction settings.
A scene that loses and regains its graphics context repaints the latest usable
frame. Glass can also be turned off through `BzsMaterial.Solid` or the browser's accessibility
preferences. Core handles the scene and source contract with no dependency on
`Bzs.Blazor.Effects`.

## Compare glass in the catalog

Open **Compare glass** in a component example with an optical background.
On ribbon previews, enable **Fine stripes** to make the texture easier to
follow. The tooltip, drawer, icon button, menu, menu item and popover
start with these stripes. Switch the option off to see the smoother ribbon.
In a modal example, choose a setting before opening the panel.

1. Switch on **Disable blur**. Look for sharper detail behind the surface.
2. Restore blur, then switch on **Disable refraction**. Check where a stripe
   crosses a curved edge. The centre should stay in place.
3. Select **Reset optics** to return to the original image and settings.

The controls change the preview. The copied Razor snippet keeps the component
and its selected example settings. Use the Material Lab to tune the values
and export the material for your application.
