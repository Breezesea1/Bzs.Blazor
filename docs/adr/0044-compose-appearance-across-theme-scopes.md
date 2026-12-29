# Compose control appearance across theme scopes

In the redesign, a control exposes only the appearance choices that apply to
it. Visual treatment, semantic colour, control size, shape, material and
density can vary independently. Settings resolve from library defaults through
the application and enclosing theme scopes to the individual control, with
each level overriding only the choices it supplies.

## Trade-offs

The 0.7.0 button combines `Danger` and `Outline` in one variant list. Each
new combination would require another named variant. Separate colour and
treatment let a caller request an outlined destructive action and later
change its size without changing its meaning.

Replacing the entire theme for a local change would require a grid to copy
the application's palette just to turn off glass. A scoped override lets
the grid keep its solid surface when the application changes brand colour.

## Consequences

- An Anchored Overlay inherits the Theme Scope of its trigger. A service
  dialog or toast can be invoked without a visible trigger, so its default
  comes from the overlay host. Callers can supply an explicit local scope
  for a contextual notification. This preserves the distinct responsibilities
  of [anchored overlays](0025-use-a-separate-anchored-overlay-module.md)
  and the [command host](0009-separate-public-overlay-semantics-and-share-internal-infrastructure.md).
- Ordinary controls retain useful defaults without a theme provider. No
  additional global container is required to use a single control.
- Share size, density and severity types where their meanings agree. A
  control can have a local size within the density of its surroundings.
- Preserve the strongly typed theme model from
  [ADR 0013](0013-expose-strongly-typed-semantic-theme-tokens.md).
  Exports and overrides follow the same
  [CSP rules](0020-make-built-in-themes-csp-safe-and-require-a-nonce-for-runtime-theme-css.md)
  and [accessibility requirements](0012-target-wcag-2-2-aa-without-claiming-application-compliance.md)
  as the built-in components.
