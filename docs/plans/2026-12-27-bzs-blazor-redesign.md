# Bzs.Blazor redesign

The redesign starts from Bzs.Blazor 0.7.0. The [product specification](https://github.com/Breezesea1/Bzs.Blazor/issues/49)
contains the user stories, implementation decisions, acceptance scenarios
and open details. This plan records delivery order and the migration baseline.

## Delivery order

| Phase | Work | Check before carrying the work forward |
| --- | --- | --- |
| P0 | Reorganise shared contracts and responsibilities, introduce the optional package and inventory migrations | Core works by itself. Effects depends on core in one direction. |
| P1 | Typed themes, semantic tokens, scopes, sizes and density | A scoped override inherits unrelated settings across theme changes. |
| P2 | Glass Material, Interaction Light, motion and controlled optical rendering | Source loss preserves an in-progress edit and idle lighting settles. |
| P3 | Buttons, inputs, selectors, switches, dialogs and the Material Lab | An edit journey uses real controls with pointer and keyboard input. |
| P4 | Remaining existing components | Every control in the baseline has a verified migration in light and dark modes. |
| P5 | DataGrid architecture and features | Queries, selection, saved layouts, editing and provider failure recovery work together. |
| P6 | General-purpose additions | The workflows in stories 41–52 have usable examples and behaviour checks. |
| P7 | Creative Effects and Effects Lab | All ten families work with local assets and reproducible presets. |
| P8 | Bilingual Demo Catalog and scenario examples | Both demo hosts preserve navigation, culture and direct links. |
| P9 | Integration, accessibility, performance, package, AOT and migration verification | A separate consumer verifies each package combination and the migration guide. |

Keep each phase verifiable. See the [preview notes](../releases/0.10.0-preview.1.md) for release scope.
The 0.7.0 build and its repository guidance still assume one package. Align
that guidance, solution, static assets and package checks when introducing
the second package in P0.

## P0 migration baseline

The 0.7.0 runtime contains 51 Razor component definitions. This inventory
records the starting point and the workflows to preserve as contracts move.
The [migration inventory](../verification/component-migration.md) links each definition
to its compiled example and catalog route.

| Area | Existing components | Migration check |
| --- | --- | --- |
| Foundation | BzsThemeProvider, BzsSurface, BzsIcon, BzsButton | Theme defaults, scopes, focus, role-based depth, icon labels and pressed or busy states |
| Entry | BzsField, BzsTextInput, BzsTextArea, BzsPasswordInput, BzsNumberInput, BzsDateInput, BzsFileUpload | Binding, validation, static form output, culture and file selection |
| Choice | BzsAutocomplete, BzsCheckbox, BzsMultiSelect, BzsRadioGroup, BzsSelect, BzsToggle | Controlled values, Option List keyboard handling, asynchronous suggestions and disabled states |
| Layout | BzsAppBar, BzsAppShell, BzsContainer, BzsDivider, BzsGrid, BzsGridItem, BzsMainContent, BzsNavigationDrawer, BzsSpacer, BzsStack | Direction, reflow, density and responsive navigation |
| Navigation | BzsBreadcrumbs, BzsNavItem, BzsNavMenu, BzsPagination, BzsTabItem, BzsTabs | Current destination, controlled navigation, tab focus and page changes |
| Anchored surfaces | BzsContextMenu, BzsMenu, BzsMenuItem, BzsPopover, BzsTooltip | Trigger scope, placement, keyboard and dismissal order |
| Service and modal surfaces | BzsDialog, BzsDrawer, BzsOverlayHost, BzsToast | Host scope, explicit overrides, focus return, typed outcomes and disposal |
| Status and feedback | BzsAvatar, BzsBadge, BzsChip, BzsEmptyState, BzsMessage, BzsProgress, BzsSkeleton | Meaning, sizes, severity, loading stability and forced colours |
| DataGrid | BzsDataGrid, BzsDataGridColumn | Typed columns, client queries, provider refresh, accepted rows, selection, layout and templates |

### Contract changes to document

| Existing contract | Agreed direction |
| --- | --- |
| Single runtime package and namespace | Keep core registration and namespace. Add the optional Effects package and matching namespace. |
| Button variants combine treatment and colour | Move destructive intent into semantic colour and choose the visual treatment separately. |
| BzsButtonSize, BzsAvatarSize, BzsSkeletonSize | Use BzsSize where the relative meaning agrees. Map dimensions by control type. |
| BzsMessageSeverity and BzsToastSeverity | Use BzsSeverity for common meanings. |
| BzsDataGridDensity and BzsDensity | Use the shared BzsDensity while preserving local overrides. |
| Base, Inset, Raised and Overlay surface levels | Select the role-specific depth. In particular, separate a floating menu from a modal dialog. |
| Page, PageSize, SearchText, Filters, Sort, Sorts and their callbacks | Group accepted changes in the Grid Query. Preserve sort priority, reset and correction behaviour. |
| SelectedItem, SelectedItems, selection mode and item keys | Represent Grid Selection independently and preserve off-page choices. |
| HiddenColumnKeys, resize events and pinned column settings | Represent Grid Layout independently and document restoration of saved settings. |

Record exact replacement signatures and any persisted-data conversion when
the corresponding types are defined. Update in-repository callers before
retiring superseded paths. No compatibility layer is required.

## Components and public interfaces

Review existing controls, shared behaviour, parameters, events, templates and
interaction states. Compare common workflows with mature component libraries
and prioritise missing capabilities by their usefulness across applications.
The redesign may replace public interfaces outright. Document breaking changes
and migration steps in line with [ADR 0017](../adr/0017-release-under-mit-and-stabilize-through-local-semver-packages.md).

### General-purpose coverage

Prioritise foundations, common form controls, trees, complex layouts and
data display. The full roadmap includes the following capabilities. Some can
extend existing components or be composed from them.

| Area | Coverage |
| --- | --- |
| Foundations | Typography, links, icon buttons, button groups and split buttons |
| Layout | Cards, panels, splitters, toolbars, scroll areas and aspect ratios |
| Navigation | Tree views, steppers, accordions, docks and command palettes |
| Forms | Sliders, range sliders, ratings, colour and time pickers, date ranges and combined date and time entry |
| Advanced entry | Tag, masked and PIN inputs, tree selection and cascading selection |
| Data display | Lists, virtualised lists, timelines, descriptions, statistics and carousels |
| Data operations | DataGrid, tree grids, transfer lists and drop zones |
| Feedback | Confirmations, notification centres, banners, spinners and result views |
| Utilities | Clipboard actions, keyboard shortcuts, resize handles and focus containment |

Evaluate specialised capabilities separately over the longer term, including
the case for additional packages. Candidates include charts, scheduling,
Gantt and Kanban views, rich text, Markdown and code editors, image and video
viewers, 3D model viewers and AI chat. Their inclusion in the core package
remains undecided.

### Public interface conventions

Follow [ADR 0044](../adr/0044-compose-appearance-across-theme-scopes.md).
Use `Variant` for visual treatment, `Color` for semantic colour, `Size` for
relative control size, `Shape` for geometry, `Material` for surface treatment
and `Density` for information density. Expose only relevant choices.

| Shared type | Existing concepts to unify |
| --- | --- |
| `BzsSize` | Button, avatar and skeleton sizes |
| `BzsSeverity` | Message and toast severity |
| `BzsDensity` | Theme and DataGrid density |

### DataGrid

Treat DataGrid as a priority. Separate [Grid Query, Grid Selection and Grid Layout](../adr/0046-control-grid-query-selection-and-layout-independently.md)
before expanding behaviour. Keep editing, grouping, virtualisation, providers
and templates distinct. Simple grids need only data and typed columns.
Preserve existing workflows while working towards the following coverage.

| Area | Target |
| --- | --- |
| Data | Local collections, asynchronous providers and virtual scrolling |
| Columns | Freezing, drag reordering, resizing and visibility |
| Queries | Multi-column sorting, combined filters and advanced filtering |
| Editing | Row, cell and batch edits with validation |
| Selection | Single, multiple, range and cross-page selection |
| Grouping | Expandable groups and group aggregates |
| Personalisation | Layout configuration and state import and export |
| Operations | Keyboard navigation, copying and CSV export |
| Presentation | Master-detail views, tree data and responsive layout |

## Visual system

Use the [visual system specification](../specs/2026-12-27-bzs-blazor-visual-system.md)
for the built-in themes, all components and the Demo Catalog. It defines
the default values, composition rules, interaction states and acceptance
scenarios for the redesign. Consumers retain control of their brand.

Apply [layered glass and shared interaction light](../adr/0042-use-layered-glass-and-shared-interaction-light.md)
and retire the separate neumorphic appearance. Resolve geometry and depth
by [surface role](../adr/0045-resolve-geometry-and-depth-by-surface-role.md).
When migrating a component, check its resting appearance, combined states
and solid fallback in both colour schemes.

## Creative effects

Develop a full library of creative interactions and WebGL effects in the
[optional effects package](../adr/0043-ship-creative-effects-as-an-optional-package.md).
Support built-in effects, composition and custom shaders. Keep standard
control feedback in the core package.

Prioritise optical materials, animated backgrounds, text animation, edge
lighting and micro-interactions. Design original implementations for all
ten families below.

| Family | Coverage |
| --- | --- |
| Text | Per-character reveals, gradients, typing, disassembly, blur reveals, rolling numbers and particle text |
| Motion | Reveals, fades, slides, scaling, springs, staggered sequences and morphing |
| Backgrounds | Aurora, fluid gradients, particles, star fields, beams, waves, grids and noise |
| Optical materials | Liquid glass, refractive lenses, dispersion, metallic surfaces, reflections and moving highlights |
| Edges | Travelling beams, luminous borders, gradient strokes, pulsing light and spotlights |
| Pointer interactions | Attraction, trails, ripples, following lights and tilt |
| Creative components | Animated cards, docks, pill navigation, fluid menus, 3D carousels and galleries |
| Page transitions | Fades, ripples, distortion, pixelation and shape transitions |
| WebGL | Shader surfaces, particle systems, fluid effects, dynamic textures and 3D scenes |
| Status | Thinking orbs, voice waveforms, loading, success and failure feedback |

## Demo Catalog and labs

Provide a Landing Page, setup and migration guides, design system, dedicated
component pages, both labs, scenario examples and release history. Preserve
the existing bilingual navigation and shareable links across hosts. Give
each component an editable preview, copyable Razor, parameter, event and
template documentation, keyboard and accessibility guidance, related
components and source access.

Use production components in the Material Lab to compare lighting, glass, shape, colour,
typography, spacing and motion against plain and complex backgrounds in both
theme modes. Let visitors export a strongly typed C# theme, an external CSS
custom property file, editable JSON that the lab can import again, and Razor
usage examples. Preview the same [configuration precedence](../adr/0044-compose-appearance-across-theme-scopes.md)
that a consuming application uses.

Give each effect an interactive preview in the Effects Lab. Visitors can try
presets and combinations, change parameters, switch themes and backgrounds,
compare quality levels and inspect measured rendering performance. Expose the
component source, generate copyable Razor for the current settings, and let
visitors export the effect configuration.
