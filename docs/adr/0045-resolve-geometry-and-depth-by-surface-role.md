# Resolve geometry and depth by surface role

The redesign gives each control a relative size within its density and assigns
radius and depth by the role of the surface. A menu and a modal dialog can
both use advanced glass while differing in curvature and elevation. The
[visual specification](../specs/2026-12-27-bzs-blazor-visual-system.md)
defines the scales and interaction states.

## Trade-offs

The 0.7.0 theme uses the same radius for controls, containers and overlays.
One overlay treatment is easy to apply consistently, but gives a compact
menu the same depth as a modal dialog. Independent values in each component
would let the two diverge at the cost of making theme changes unpredictable.
Shared roles let the theme distinguish them while keeping the same treatment
for a menu and an open select panel.

Desktop layouts default to Compact and touch layouts to Comfortable.
Both can mix small and large controls. This gives a toolbar room for small
secondary actions while preserving usable touch targets. Explicit application,
scope and control settings follow [ADR 0044](0044-compose-appearance-across-theme-scopes.md).

## Consequences

- For the redesign, this supersedes the radius range and density defaults in
  [ADR 0019](0019-default-to-compact-productivity-oriented-visual-density.md).
  Dense lists and data rows remain flat.
- This refines [ADR 0030](0030-route-every-component-surface-through-semantic-tokens.md).
  Semantic tokens still govern every surface. Floating and Modal have distinct
  shadow and radius treatments. Tightly nested corners share a centre.
- The four reasons to draw a [Surface Edge](0037-draw-a-border-only-where-depth-cannot-carry-the-edge.md)
  still apply. Focus, selection and errors remain visible together, including
  when the browser suppresses shadows.
- The migration guide must show how a former Overlay maps to Floating for
  a menu and Modal for a dialog. A single replacement for every Overlay
  would give one of those surfaces the wrong depth.
