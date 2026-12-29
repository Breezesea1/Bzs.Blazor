# Ship creative effects as an optional package

The redesign introduces `Bzs.Blazor.Effects`, an optional NuGet package that
depends on `Bzs.Blazor`. The core package owns the standard controls, Glass
Material, Interaction Light and common motion. Applications can use these
without installing the creative effects or their graphics dependencies.

## Trade-offs

[ADR 0005](0005-publish-one-package-for-the-first-release.md) chose a single
package for the first release. Creative interactions, WebGL scenes and custom
shaders now have distinct consumers and dependencies. Two packages let an
application that uses a grid and a form omit those assets at the cost of
maintaining and verifying a second package.

## Consequences

- Extend [ADR 0006](0006-organize-source-by-concept-and-keep-one-public-namespace.md)
  to one public namespace per package. Core retains `Bzs.Blazor` and optional
  components use `Bzs.Blazor.Effects`. Both keep the `Bzs` prefix. A consumer
  importing the core namespace sees the same controls whether or not the
  application also references Effects.
- The core keeps the dependency policy in
  [ADR 0002](0002-keep-the-core-free-of-third-party-ui-libraries.md).
  The effects package may use graphics libraries such as Three.js. It ships
  the required assets locally and loads them on demand. Consumers need
  neither a Node build nor a CDN.
- Effect authors can use built-in components, compose effects and supply
  custom shaders. The browser handles per-frame lighting and animation so
  a pointer movement never needs a server round trip to draw its next frame.
- The two-package decision applies to the redesign. The 0.7.0 solution and
  release process still produce a single runtime package.
