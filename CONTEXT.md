# Bzs.Blazor

Bzs.Blazor is a personally maintained, general-purpose Blazor component library. It provides reusable UI and visual-system building blocks without depending on a particular business application.

## Language

**Bzs.Blazor**:
The general-purpose component library and visual system developed in this repository for reuse across unrelated Blazor applications.
_Avoid_: CoreApi UI package, DY3D-only design system, Radzen replacement project

**Reference Application**:
An existing application whose proven UI behavior and components may inform Bzs.Blazor without becoming a runtime, domain, or project dependency. Its needs are evidence for capability candidates, not implementation commitments; CoreApi and CoreApi.Client are the initial reference applications.
_Avoid_: Host application, source project, required dependency

**Capability Candidate**:
A general-purpose Bzs.Blazor capability proposed from reference demand or framework analysis and awaiting an Adopt, Hold, Reject, or Merge decision.
_Avoid_: Migration blocker, required feature, parity gap

**Architecture Candidate**:
A structural improvement proposal for Bzs.Blazor code that already exists: the ownership, depth, or seam of its modules and how work is shared between them, rather than the capabilities the library offers. When it reaches an Adopt, Hold, Reject, or Merge decision it is recorded in `docs/agents/architecture-history.md`. Distinct from a Capability Candidate, which proposes new general-purpose capability from reference demand.
_Avoid_: Capability Candidate, refactor task, code-quality issue

**Verification Tier**:
A cumulative level of verification selected for the risk a change carries. Each tier includes the checks of the tier below it, and the repository names one entry point per tier in `docs/agents/verification-tiers.md`. The point is choosing the cheapest tier that covers the change; a higher tier never replaces a lower one.
_Avoid_: Test level, pipeline stage, coverage target

**Release Gate**:
The complete pre-release verification set a package must pass before publication: every Verification Tier plus the environment-owned checks and provenance requirements that cannot be reproduced on an arbitrary developer machine.
_Avoid_: Build step, CI job, release checklist

**Neumorphic Surface**:
A semantic surface treatment that uses restrained highlight and shadow to communicate raised, inset, or overlay depth while preserving contrast and information density.
_Avoid_: Shadow on every element, soft block, global embossing

**Glass Material**:
A surface treatment that reveals some of its surroundings through translucency, softened detail and reflected light. It gives controls and floating surfaces a distinct depth while keeping their labels clear.
_Avoid_: Blur, transparent theme

**Glass Quality**:
The level of optical detail in a **Glass Material**, independent of **Theme Mode**. Basic glass softens the background, advanced glass adds responsive highlights and press feedback, and optical glass also bends the visible background.
_Avoid_: Theme mode, opacity, control size

**Optical Background**:
An image, gradient or changing scene supplied for **Glass Material** to refract and reflect. Several surfaces can share the same background, including one produced by a **Creative Effect**.
_Avoid_: Screen capture, page contents, glass quality

**Interaction Light**:
A shared light that follows the pointer across neighbouring surfaces and responds to a press. Two controls can catch the light at once while each retains its own hover, focus and selection indicators.
_Avoid_: Hover colour, selection highlight, focus ring

**Creative Effect**:
A reusable visual or interactive experience an application chooses for its content, such as an animated background. It has a purpose of its own beyond a standard control's response to input.
_Avoid_: Button state, theme mode

**Surface Depth**:
How far a surface appears to sit above or below its surroundings. A recessed field and a raised button can share the same **Glass Quality** while expressing different depths.
_Avoid_: Stacking order, glass quality, shadow strength

**Surface Edge**:
The reason a surface needs a boundary, whether to reveal its extent when the fill is insufficient, separate a floating surface from its surroundings, divide a container or communicate state. **Surface Depth** and moving reflections alone require no edge.
_Avoid_: Border style, card border, outline rule

**Theme Mode**:
The active light, dark, or system-following appearance selected by a consumer application and rendered by the Bzs.Blazor theme provider.
_Avoid_: Stored theme, application preference, color scheme setting

**Theme Scope**:
An area of an application that shares appearance settings. A nested scope can change one choice, such as using solid surfaces in a grid, and inherit the surrounding choices, such as the brand colour.
_Avoid_: Theme mode, separate theme

**Density**:
How tightly an interface arranges information and controls. Compact and comfortable layouts can both contain a mix of control sizes.
_Avoid_: Control size, font size

**Control Size**:
The relative size of a control within the current **Density**. A small button remains smaller than its medium neighbour when both move to a comfortable layout.
_Avoid_: Density, fixed height

**Anchored Overlay**:
Transient content positioned relative to an on-page anchor or invocation point, including popovers, tooltips, menus, context menus, autocomplete suggestions, select panels, and date picker calendars.
_Avoid_: Floating panel, popover infrastructure, portal

**Option List**:
A set of selectable options presented in an Anchored Overlay, together with which option is currently active for keyboard interaction. Distinct from the selection itself, which the owning control holds and may be single or multiple.
_Avoid_: Dropdown, listbox state, option collection

**Provider Request Lifecycle**:
Which asynchronous data request is current for a provider-backed component, and the accepted page, failure, and loading state derived from it. It owns queueing a request raised before interactive rendering, dropping a request equal to the one already started, cancelling a superseded call, and keeping the last accepted page visible across a failure. Distinct from the controlled parameters the consumer supplies, which describe the request the component would like to be current.
_Avoid_: Refresh flag, loading state, request queue

**Grid Query**:
The requested search, filters, ordered sorts and paging choices that determine which records a DataGrid should show. The **Provider Request Lifecycle** tracks how that request is fulfilled.
_Avoid_: Accepted rows, loading state, complete grid state

**Grid Selection**:
The records a user has chosen in a DataGrid, including choices outside the current page. Changing the visible page can leave the selection intact.
_Avoid_: Focused cell, current page, expanded rows

**Grid Layout**:
The arrangement of a DataGrid's columns, including order, widths, visibility and pinned positions. A user can restore this arrangement independently of the **Grid Query** and **Grid Selection**.
_Avoid_: Page layout, density, complete grid state

**Current Provider Call**:
The one asynchronous provider operation that is still eligible to produce an accepted outcome at a point in time. Its outcome is succeeded, failed, or superseded, and starting a replacement makes the earlier operation ineligible. Distinct from the Provider Request Lifecycle, which owns request identity, queueing, retry, retained state, and what a provider-backed component presents.
_Avoid_: Provider Request Lifecycle, loading state, retry policy

**Period Menu**:
One of the two Option Lists in a date picker's calendar header through which a visitor jumps the calendar to another month or year. It owns which of the two is open, which option is active for keyboard interaction, and the typeahead buffer letter keys accumulate into; the owning control moves the calendar view and renders the options.
_Avoid_: Month dropdown, year selector, header combobox

**Demo Catalog**:
The shared set of documentation pages, interactive showcases, and chrome, hosted in `site/Bzs.Blazor.Site.Catalog` and reused by the standalone WebAssembly and server site hosts, through which visitors explore the component library. All visitor-facing copy is bilingual: zh-Hans is the default culture and en-US is available through the language switcher.
_Avoid_: Demo app, sample site, playground

**Material Lab**:
The part of the **Demo Catalog** where visitors compare appearance and interaction settings on real components and export a theme for use in an application.
_Avoid_: Separate design app, static swatch gallery

**Effects Lab**:
The part of the **Demo Catalog** where visitors try a **Creative Effect**, adjust its settings, compare quality and rendering cost, and take the configured example into an application.
_Avoid_: Material Lab, static effect gallery

**Demo Catalog Destination**:
A stable visitor-reachable location within the Demo Catalog that retains one identity across navigation, discovery, and host-specific visitor journeys. Its identity is independent of the active culture and of the host a visitor arrived through.
_Avoid_: Page, NavItem, MenuEntry

**Demo Catalog Chrome**:
The visitor-facing presentation of Demo Catalog Destinations, which supplies their bilingual names, descriptions, and section grouping for the destinations a given host actually offers.
_Avoid_: Nav model, menu builder, destination view model

**Demo Destination Link**:
The address a visitor follows to reach a Demo Catalog Destination, carrying the host base path and the visitor's current culture alongside any destination-specific query and fragment.
_Avoid_: Href, route, URL helper

**Landing Page**:
The `/` route of the Demo Catalog, which introduces Bzs.Blazor to first-time visitors and routes them toward installation, the component groups, and releases. Its copy is bilingual (zh-Hans and en-US) with zh-Hans as the primary language.
_Avoid_: Home page, overview page, dashboard

**Showcase Section**:
One demonstration within a Demo Catalog Destination: a bilingual heading, an optional description, and a live example of the components being shown. Its heading names the section for assistive technology, and a page contributes the wrapper appearance rather than restating the structure.
_Avoid_: Demo panel, section header, example block
