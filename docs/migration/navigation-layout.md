# Navigation and workspace layout

Existing navigation, pagination, tabs and layout components keep their binding contracts. Apply the redesign's appearance through the enclosing Theme Scope. Compact and Comfortable spacing both use the same `BzsSize` scale.

| 0.7.0 usage | Redesign usage |
| --- | --- |
| `BzsSurfaceLevel.Base` on `BzsAppBar` | Use `BzsSurfaceLevel.Flat`. |
| `BzsSurfaceLevel.Overlay` on `BzsAppBar` | Use `BzsSurfaceLevel.Floating` for a detached surface. Modal layers use `BzsSurfaceLevel.Modal`. |
| Horizontal breadcrumb overflow | Labels and the full trail wrap in logical reading order. Remove consumer styles that force `inline-size: max-content` or `white-space: nowrap` on breadcrumb lists. |
| Clipped or horizontally scrolled pagination controls | Page controls wrap. `Compact` still replaces the numeric range with a localized summary. |
| Drawer opener replaced while the drawer is open | Keep the opener mounted so focus can return to it when the drawer closes. |

Use `BzsNavMenu` around related `BzsNavItem` links. Use exact `Match` when only one destination should be current, or supply `Active` from application-owned routing state. Pass a current trail to `BzsBreadcrumbs` when the destination changes. The last breadcrumb is current by default.

`BzsPagination.Page` is one-based. `PageChanged` requests a page. Update `Page` and `PageCount` together after loading a replacement range. Left and Right move focus between enabled commands in the visible direction, and Home and End move to the first and last enabled commands. Enter and Space invoke the focused button.

`BzsTabs.ActiveValue` and `ActiveValueChanged` support controlled selection. Automatic activation proposes the focused tab when an arrow key moves focus. Manual activation waits for Enter or Space. Horizontal tabs follow text direction, vertical tabs use Up and Down, and both support Home and End. Keeping an accepted page or tab value preserves its content when a request is declined.

## Compose a responsive shell

```razor
<BzsAppShell>
    <BzsNavigationDrawer Id="workspace-navigation" Open="@_open" OpenChanged="SetOpen"
                         InitialFocusSelector="#workspace-close" AccessibleName="Workspace navigation">
        <BzsButton Id="workspace-close" Click="Close">Close navigation</BzsButton>
        <BzsNavMenu AccessibleName="Destinations">
            <BzsNavItem Label="Projects" Href="projects" />
        </BzsNavMenu>
    </BzsNavigationDrawer>
    <BzsAppBar>
        <BzsButton Click="Toggle" aria-controls="workspace-navigation" aria-expanded="@(_open ? "true" : "false")">
            Navigation
        </BzsButton>
        <BzsSpacer />
        <BzsButton Click="Save">Save</BzsButton>
    </BzsAppBar>
    <BzsMainContent>
        <BzsContainer>
            <BzsGrid>
                <BzsGridItem Xs="12" Md="8">Project details</BzsGridItem>
                <BzsGridItem Xs="12" Md="4">Review history</BzsGridItem>
            </BzsGrid>
        </BzsContainer>
    </BzsMainContent>
</BzsAppShell>
```

In this composition `SetOpen(bool)` accepts an open-state request, `Toggle` toggles `_open`, and `Close` clears it. The responsive drawer docks from `48rem` and overlays the shell below that breakpoint. Match the opener's `aria-controls` to the drawer's `Id` so modal dismissal can return focus after pointer and keyboard activation. Put the drawer before the app bar and main content so the docked width applies to both. Set `Position` to `Start` or `End` for a logical edge. Use `BzsStack` with `Wrap="BzsStackWrap.Wrap"` to reflow action groups and `BzsDivider` to mark semantic divisions.

## Arrange workspace content

- `BzsSplitter` accepts `FirstPaneSize` as a percentage of the space available to the two panes. Set `MinimumFirstPaneSize`, `MaximumFirstPaneSize` and `KeyboardStep` in the same units. Supply `Toolbar`, `FirstPane` and `SecondPane` fragments. In `Horizontal` orientation, Left and Right resize in the visible direction. In `Vertical` orientation use Up and Down. Home and End apply the limits. A drag previews the size locally and requests one change on release. A cancellation or declined request keeps the accepted size.
- `BzsPanel` groups content with a title and optional `HeaderContent`. `BzsCard` adds an elevated article with a heading, body and `Actions`. Use CSS custom properties `--bzs-panel-inset`, `--bzs-panel-radius` and `--bzs-card-radius` to tune a composition. A card inside the panel uses its inset corner radius.
- `BzsScrollArea` is a named region and supports normal browser keyboard and touch scrolling. Set `AccessibleName` for the content and `--bzs-scroll-area-max-block-size` to fit the surrounding layout. If an adjacent heading names the area, pass `aria-labelledby`.
- `BzsAspectRatio.Ratio` accepts `BzsAspect.Square`, `Standard`, `Photo`, `Widescreen` or `Portrait`. Use `--bzs-aspect-ratio` from a stylesheet for another width-to-height ratio, and `--bzs-aspect-object-fit` for media fitting. Place captions and large action groups outside the media area so they can reflow independently.

## Navigate hierarchies and forms

Supply `BzsTreeView.Nodes` as a hierarchy of `BzsTreeNode` records with globally unique ids within the tree. `CurrentId` tracks the accepted destination, and `ExpandedIds` tracks branch expansion independently. Accept the requests from `CurrentIdChanged` and `ExpandedIdsChanged` in the parent. Use Up and Down for visible nodes, Home and End for the range, and the inline forward and backward arrows to open or close a branch or move between a child and its parent. Enter, Space and a pointer activate an available destination or toggle a branch. Stable ids preserve the current path when refreshed records replace the old instances.

Use `BzsStepper.Steps` with `CurrentId` and `CompletedIds`. `CurrentIdChanged` requests a step. A `StepContent` template keeps inactive step content mounted. Use `BzsAccordion.Items` with `ExpandedIds` and `ExpandedIdsChanged` to open sections inside the form. Accordion headers support Up, Down, Home and End for focus, and Enter or Space to toggle. Step and section buttons are form-safe.

On an invalid form submission, the application can accept the step and section associated with the field, then focus the field in `OnAfterRenderAsync`. Associate the error using `aria-describedby` and mark the field `aria-invalid` while the correction is required. Mark steps complete after the application accepts the result.

## Invoke commands and browse media

Pass `BzsDockAction` definitions to `BzsDock.Actions` and handle `ActionInvoked` by id. For a palette opener, give the palette an `Id` and use the same value for the action's `Controls`. The dock's `Shortcut` exposes the hint to assistive technology.

Use `BzsCommandPalette.Open` and `OpenChanged` for visibility. The palette requests opening on Ctrl+K or Command+K outside editors. `EnableShortcut` can disable this binding. Up and Down move through enabled matches, Enter invokes `CommandInvoked` with the command id, and Escape requests dismissal. For a pointer launcher, set the button’s `aria-controls` or the dock action’s `Controls` to the palette `Id`, including while closed. The same id identifies the mounted dialog. Closing returns focus to the invoking context when it is still present. Publish a list of `BzsCommand` records with stable ids and place the result of a command in application state.

Set `BzsCarousel.Items`, `CurrentId` and `CurrentIdChanged` to browse `BzsCarouselItem` records, and use `ItemContent` for media. The carousel wraps in either direction. Left and Right on its controls follow text direction, and Home and End select the first or last item. Horizontal touch gestures browse the viewport. If a selected item is removed, the first available item is displayed while the application reconciles its selection. The carousel announces the visible item and its position and respects reduced motion.
