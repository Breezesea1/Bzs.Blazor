# Bzs.Blazor visual system

**Status** — Accepted design for the [redesign](../plans/2026-12-27-bzs-blazor-redesign.md)
following 0.7.0. The released package still uses its existing theme.

The library and the Demo Catalog share these defaults. A consumer can change
the brand, density or material of a region without rebuilding its controls.
Resolve each setting from built-in defaults through the application and nested
theme scopes to the component instance, as specified in
[ADR 0044](../adr/0044-compose-appearance-across-theme-scopes.md).

## Geometry

Dimensions below are in CSS pixels at the default text scale. Allow labels,
translated content and enlarged text to increase the space they need.

### Corner radii

| Shape | Radius | Typical use |
| --- | ---: | --- |
| Small | 6px | Small controls, checkboxes, tags |
| Medium | 10px | Buttons, inputs, selectors |
| Large | 14px | Cards, menus, toolbars |
| ExtraLarge | 20px | Dialogs, drawers, large floating panels |
| Pill | 999px | Switch tracks, capsule buttons, status labels |
| Circle | 50% | Avatars and circular icon buttons with equal sides |

For tightly nested rounded rectangles, subtract the inset between the two
edges from the outer radius, with a minimum of zero. A segmented control
with a 10px track radius and a 3px inset has a 7px indicator radius.
Independent controls inside a dialog keep their own role's radius.

### Density and control size

Desktop layouts default to Compact. Touch layouts default to Comfortable.
Density sets the spacing of the surrounding interface, including gaps, table
rows, menus and content padding. Size selects a control's relative dimensions
within that density. The following heights apply to single-line controls.

| Size | Compact | Comfortable |
| --- | ---: | ---: |
| ExtraSmall | 24px | 32px |
| Small | 30px | 38px |
| Medium | 36px | 44px |
| Large | 42px | 50px |
| ExtraLarge | 48px | 56px |

Keep small controls easy to activate on touch screens. Give them enough hit
area and spacing to avoid overlapping neighbours. A density change preserves
the relative order of sizes. For example, a Small and Medium pair changes
from 30px and 36px to 38px and 44px.

## Colour, type, spacing and icons

| Property | Default |
| --- | --- |
| Brand | Blue-violet `#584BE4` |
| Dark theme accent | `#A9A2FF` |
| Surfaces | Cool neutrals tuned independently for light and dark |
| Typography | Native system fonts with Chinese fallbacks |
| Body and supporting text | 14px and 12px |
| Heading sizes | 16px, 20px, 24px, 32px |
| Font weights | 400, 500, 600, 700 |
| Base spacing unit | 4px |
| Spacing steps | 2px, 4px, 8px, 12px, 16px, 20px, 24px, 32px, 40px, 48px |
| Icons | [Lucide](../adr/0011-embed-a-curated-extensible-lucide-icon-set.md) at 16px, 20px or 24px with 1.5–2px strokes |

Give success, warning, error and information their own foreground, background,
edge and interaction colours in both schemes. Use the foreground paired with
each fill. Check contrast against the visible result, including the backdrop
and any reflections.

For example, white text on solid `#584BE4` has a contrast ratio of 5.93:1.
Reusing white text on solid `#A9A2FF` drops it to 2.26:1. The 0.7.0 dark
theme's `OnPrimary` value of `#171C22` gives 7.59:1 on that same fill.
These examples cover opaque colours only.

## Material

Use [layered glass](../adr/0042-use-layered-glass-and-shared-interaction-light.md)
on interactive and floating surfaces. Keep text, data and active editing
clear. The quality setting controls how the surface responds to light.
Its depth describes where it sits relative to surrounding surfaces.

| Setting | Default |
| --- | --- |
| Glass quality | Advanced |
| Panel opacity | 72% |
| Background blur | 18px |
| Background saturation | 135% |
| Main light | Upper left |
| Edge highlight | 1–1.5px |
| Interaction Light intensity | 65% |
| Interaction Light radius | Approximately 60px |
| Refraction strength in Optical quality | 10px |

Basic glass softens and tints the background. Advanced adds layered
highlights, shared Interaction Light and press feedback. Optical adds GPU
refraction and Fresnel reflection where a usable background source exists.
Fall back to the supported level if the source or renderer becomes unavailable.
Turning glass off gives solid surfaces and preserves the selected colour scheme.

Apply the backdrop treatment once to a shared layer. Within that layer use
fills, highlights and depth to distinguish individual controls. A dialog can
soften the scene behind it while its input and button retain different shapes
and responses to light. A standalone control can blur its own backdrop.
An explicit Optical Background starts a new sampling layer. When Optical is
active, apply blur and saturation to the refracted source in the same pass
and leave the foreground text sharp. Varying the blur must soften a detailed
source. Varying refraction must shift details near a curved edge more than
they shift in the centre. Use a striped source for this check. A solid fill
alone cannot demonstrate displacement.

| Surface | Treatment |
| --- | --- |
| Button | Slightly convex, soft reflection, visible press response |
| Input | Recessed well that becomes more opaque during editing |
| Select | Slightly raised with a visible expansion affordance |
| Segmented control | Recessed track with a raised moving selection indicator |
| Dialog | More substantial glass edge, clear separation from the scene |
| DataGrid | Stable, flat rows and editing surfaces, glass on toolbars and floating actions |

## Depth and edges

Use shared semantic shadow tokens with a consistent light direction.
Tune shadow colour and strength independently for each theme mode.

| Surface depth | Typical use | Treatment |
| --- | --- | --- |
| Flat | Table rows, lists, content | No cast shadow |
| Inset | Fields, tracks | Inner shadow and lower reflection |
| Raised | Standard buttons, selected segments | Light contact shadow |
| Elevated | Cards, floating toolbars | Soft ambient shadow |
| Floating | Menus, popovers, option panels | Contact shadow plus a wider diffuse shadow |
| Modal | Dialogs, large modal panels | Deeper ambient shadow and a scrim |

Choose a [surface edge](../adr/0037-draw-a-border-only-where-depth-cannot-carry-the-edge.md)
only to establish an unclear extent, separate a detached surface, divide an
existing container or communicate state. A moving highlight can cross an
edge without changing its meaning. In forced colours, restore visible
boundaries wherever depth would otherwise be lost.

Do not trace a uniform perimeter around every layer. Prefer a short reflection
that follows the light, a change of fill or a shadow. Use a contrasting lower
edge to identify a resting field or detached panel where needed. Keep an
explicit Outline button, keyboard focus, invalid state and selection distinct
from the moving reflection. These cues must still work on a flat background
with motion and transparency disabled.

## Motion and Interaction Light

Use smooth motion by default. A light spring is optional. Keep ordinary
control feedback in the core library and reserve magnetic attraction,
particle trails, travelling beams and distortion for
[creative effects](../adr/0043-ship-creative-effects-as-an-optional-package.md).

| Interaction | Duration | Response |
| --- | ---: | --- |
| Hover | 120ms | Brighten gradually |
| Press | 80ms | Scale a pressable surface to 98% |
| Release | 180ms | Return smoothly to rest |
| Switch | 180ms | Slide the thumb |
| Segmented control | 180ms | Move the indicator continuously |
| Dropdown | 160ms | Fade in with a slight offset |
| Dialog | 240ms | Fade the scrim and scale the panel so its text stays legible |
| Drawer | 280ms | Slide into place |
| Optional spring | 260ms | Settle with a slight rebound |

One pointer can illuminate neighbouring controls across a gap. Only the
control directly under it receives hover feedback. Strengthen the reflection
near an edge and brighten the contact area on press. Stop scheduling frames
once the light settles. Respect reduced motion and allow motion to be turned
off independently of glass. Final states must remain apparent immediately.

## State composition

Use the following responses wherever a state applies. A component can show
several states at once. Keep the selection indicator, validation message
and keyboard focus ring independently recognisable.

| State | Visible response |
| --- | --- |
| Default | Resting material and depth |
| Hover | Brightness change and Interaction Light where enabled |
| Pressed | Subtle shape and depth change |
| FocusVisible | Dedicated keyboard focus ring |
| Selected | Brand fill and selection marker |
| Disabled | Lower contrast, no Interaction Light or press feedback |
| ReadOnly | Legible content with a quieter editing affordance |
| Loading | Progress feedback with stable layout |
| Invalid | Error edge, status icon and explanatory text |
| Success | Success colour with a confirmation cue |

Target at least 4.5:1 for ordinary text and 3:1 for visual cues required to
identify an enabled control or its state. Preserve the
[accessibility target](../adr/0012-target-wcag-2-2-aa-without-claiming-application-compliance.md)
when glass, shadows and motion are unavailable.

## Acceptance scenarios

Use real controls in the Material Lab and the consuming application. Compare
light and dark modes over plain and detailed backgrounds. Verify observable
behaviour through the [browser matrix](../browser-test-matrix.md).

| Exercise | Expected result |
| --- | --- |
| Change density inside a nested toolbar | Small and Medium change together. The surrounding form keeps its own density and brand. |
| Move the pointer from Cancel to Save, then pause in the gap | Both edges can catch the light, neither action is hovered or triggered, and updates settle. |
| Focus a selected, invalid control by keyboard | Selection, the focus ring and the error remain distinguishable, including with motion and glass off. |
| Edit a field in a dialog, then return to a grid | Text remains legible during editing. Rows retain a stable fill as the background changes. |
| Disable a control next to a lit button | The disabled control stays unlit and gives no press feedback. Read-only text remains legible. |
| Start and finish a loading action | Progress and completion are apparent without shifting adjacent controls. |
| Remove optical rendering during an edit | A supported material takes over. The value, focus and validation state survive. |

For migration from 0.7.0, use the [geometry and depth decision](../adr/0045-resolve-geometry-and-depth-by-surface-role.md)
to distinguish compact floating panels from modal surfaces and to replace
the shared 10px radius with the appropriate role.
