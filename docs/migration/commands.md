# Command controls and Anchored Overlays

Use `BzsTypography` to choose the heading level that fits the page outline.
Omit `HeadingLevel` for a paragraph and use `Supporting` for secondary copy.
`BzsLink` renders an anchor with the supplied `Href`. Give icon-only actions
and related command groups names that describe their purpose.

```razor
<BzsTypography HeadingLevel="2">Report commands</BzsTypography>
<BzsTypography Supporting="true">Choose how to save the draft.</BzsTypography>

<BzsButtonGroup AccessibleName="Report actions">
    <BzsLink Href="/reports">All reports</BzsLink>
    <BzsIconButton Icon="BzsIcons.Refresh" AccessibleName="Refresh report"
                   Size="BzsSize.Small" Click="Refresh" />
    <BzsSplitButton @bind-Open="_saveOptionsOpen"
                    MenuAccessibleName="More save options"
                    PrimaryClick="SaveDraft"
                    PrimaryDisabled="@(!CanSaveDraft)"
                    MenuDisabled="@(!CanUseSaveOptions)">
        <PrimaryContent>Save draft</PrimaryContent>
        <ChildContent>
            <BzsMenuItem Text="Save a copy" Activated="SaveCopy" />
            <BzsMenuItem Text="Publish" Disabled="@(!CanPublish)" Activated="Publish" />
        </ChildContent>
    </BzsSplitButton>
</BzsButtonGroup>

@code {
    private bool _saveOptionsOpen;
}
```

The split button has two native buttons. `PrimaryClick` runs the default action.
The menu trigger requests an `Open` change through `OpenChanged`. Bind it as shown
to accept each request or handle the callback and assign the new value when your
workflow accepts it. Supply `MenuAccessibleName` in the page's language and use
`BzsMenuItem` for each alternative. Use `PrimaryDisabled` for the primary
button, `MenuDisabled` for the chevron and `BzsMenuItem.Disabled` for individual
alternatives. The owner may also set `Open` in code.

`BzsButtonGroup` wraps when space is limited and preserves the natural Tab order.
Arrow keys navigate within the open menu and skip unavailable items. Escape
requests dismissal and returns focus to the trigger when accepted. The
primary and alternative actions each keep their own callback.

## Migrate layered overlays

Use Floating geometry and depth for menus, context menus, popovers and tooltips.
Dialogs use Modal geometry and depth. When migrating overrides that used
`--bzs-radius-overlay` or `--bzs-shadow-overlay`, move the anchored-surface
values to `--bzs-radius-floating` and `--bzs-shadow-floating`. Move dialog values
to `--bzs-radius-modal` and `--bzs-shadow-modal`.

Anchored content inherits the trigger's Theme Scope, including colour scheme,
Density and Material. `BzsMenu` accepts `TriggerVariant`, `TriggerColor` and
`TriggerSize` for an individually styled trigger. The menu and popover trigger
fragments supply the content of the button. For a tooltip, apply the context's
`Attributes` to the trigger element so the description and input events reach it.

Use the existing controlled `Open` and `OpenChanged` on menus and popovers.
Open a focused context-menu target with Shift+F10 or the Context Menu key.
Positioning keeps the overlay within the viewport and uses the browser top
layer where available. Standard themes and placement work with
`style-src 'self'`. Custom runtime theme CSS uses the provider's `CspNonce`.
