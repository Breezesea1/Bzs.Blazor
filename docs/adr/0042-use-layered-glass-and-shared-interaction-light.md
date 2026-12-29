# Use layered glass and shared interaction light

The redesigned default theme places Glass Material on controls and floating
surfaces while keeping dense content and active editing clear. A shared
Interaction Light crosses gaps between controls so reflections move continuously
while only the control under the pointer shows its hover state. This replaces
[ADR 0003](0003-use-restrained-semantic-neumorphism.md) as the design direction
for the next default theme. The redesigned library will retire the built-in
neumorphic theme. Raised and recessed shapes remain available as treatments
within the new visual system. The 0.7.0 implementation still uses ADR 0003.

## Trade-offs

Refining the existing highlights and shadows would keep the current theme
model simpler, but it would leave the relationship between adjacent surfaces
static. Applying glass throughout a data grid would make reading and editing
depend too heavily on the background. The redesign uses four visual roles.

| Role | Example | Treatment |
| --- | --- | --- |
| Environment | Application background | Quiet colour with an optional gradient |
| Content | Data rows and text being edited | Stable, clear surface |
| Interaction | Controls and navigation | Local reflections and press feedback |
| Overlay | Menus and dialogs | Stronger separation from the content behind them |

## Glass quality

Ordinary controls default to advanced glass. Optical glass adds refraction
and Fresnel reflection to scenes with an explicit Optical Background.
Requiring that source for every field or button would make ordinary forms
depend on how the host draws its background.

| Quality | Visible result |
| --- | --- |
| Basic | Translucency, background blur and saturation adjustments |
| Advanced | Basic glass with layered edge highlights, Interaction Light and subtle deformation on press |
| Optical | Advanced glass with GPU shading that displaces the background and varies reflection with viewing angle |

The scene can supply an image, gradient, canvas or WebGL surface. A Creative
Effect can supply a shared texture. Sharing a background across controls
avoids allocating a WebGL context for each button or continually capturing
the page. Core can render optical glass without the optional Effects package.

When the source or renderer is unavailable, fall back to advanced, basic
or solid surfaces as supported. Preserve focus, edits and validation through
the transition. Turning glass off uses solid surfaces in the same theme.
People can reduce motion independently of their choice of light or dark
appearance.

## Shared filters and visible edges

A glass panel filters its source once. Nested controls use the filtered
background and add their own fill and light. An independent optical scene
can sample a different source. Its shader applies blur, saturation and
refraction together. Applying a second CSS blur to that result would hide
the displacement and repeat the filtering work. When the shader goes away,
the supported CSS treatment resumes.

This refines the examples in [ADR 0037](0037-draw-a-border-only-where-depth-cannot-carry-the-edge.md).
A field or detached surface can communicate its extent with a contrasting
lower edge. Layered highlights and shadows describe the rest of its shape.
A continuous stroke remains useful for an explicit Outline action, keyboard
focus, state and forced colours. It should never be added merely to indicate
that a component uses glass.

## Consequences

A pointer passing between two buttons can illuminate both without activating
either. Once the light settles, its updates stop. Disabling effects leaves
selection, keyboard focus, errors and control boundaries legible, consistent
with [ADR 0012](0012-target-wcag-2-2-aa-without-claiming-application-compliance.md)
and [ADR 0037](0037-draw-a-border-only-where-depth-cannot-carry-the-edge.md).
