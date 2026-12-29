# Collection inputs and lists

The collection components ship in the core Bzs.Blazor package. Register
`AddBzsBlazor()` in each interactive host. Use the Forms destination in the
Demo Catalog to try the components in Simplified Chinese and English.

## Tags

`BzsTagInput` binds to an `IReadOnlyList<string>` through `Value` and
`ValueChanged`. Inside an `EditForm`, it uses the binding expression to associate
validation with the model field. `Required` requires at least one accepted tag.

```razor
<BzsTagInput Label="Project tags"
             Required="true"
             Suggestions="_suggestedTags"
             @bind-Value="_project.Tags" />
```

Enter adds the draft. Arrow Down or Arrow Up navigates the optional suggestions,
Enter adds the active suggestion, and Escape dismisses the suggestions. Each
accepted tag has a named removal button. A removal returns focus to the entry
field. Backspace in an empty entry removes the final tag.

Input and suggestion values are trimmed and compared ordinally, ignoring case.
The first spelling and order are retained. Multiline and comma-separated paste
proposes one change for all new values. A declined proposal leaves the accepted
tags intact. A declined addition keeps its draft available for another edit.

## Tree selection

`BzsTreeSelect` binds a nullable string to the id of one available leaf in
the same `BzsTreeNode` hierarchy as `BzsTreeView`. The field displays the
accepted labels from the root to that leaf. Replacing nodes with fresh instances
or translated labels re-resolves the path by id. A disabled parent makes its
descendants unavailable.

```razor
<BzsTreeSelect Label="Project folder" Nodes="_folders"
               Required="true" @bind-Value="_project.FolderId" />
```

Press Enter or Space on the trigger to open the tree. Arrow Right opens a
branch or reaches its first enabled child. Arrow Left collapses a branch or
returns to its parent. The horizontal keys reverse in RTL. Arrow Up and Arrow
Down move through visible choices. Enter or Space on a leaf requests its id.
Escape or Cancel choice closes the panel and returns focus to the trigger.
Opening again expands the accepted path, including after a declined change.
The form posts the accepted id. Validate posted ids against the current tree.

## Cascading choices

`BzsCascader` binds an ordered `IReadOnlyList<string>` of option values. Supply
a label for each level and a local set of root options. The provider receives
a nonempty selected prefix and a cancellation token. Return the options for
the next level. Use unique nonempty values within each level. Reusing a value
under multiple parents allows that choice to survive a parent change.

```razor
<BzsCascader Label="Delivery path"
             LevelLabels="_deliveryLevels"
             RootOptions="_regions"
             OptionsProvider="LoadDeliveryOptionsAsync"
             Required="true"
             @bind-Value="_delivery.Path" />
```

The provider signature is
`Func<IReadOnlyList<string>, CancellationToken, ValueTask<IReadOnlyList<BzsSelectOption<string>>>>`.
An ordinary native selector is available for each resolved level. Tab advances
to the next enabled selector. A lookup superseded by a newer choice cannot
publish options or errors. A failed lookup offers Retry for its current prefix.
The path proposed to the form retains the valid prefix and drops descendants
from the first invalid value onward. A required path must select an option at
every configured level. Loading, failed and externally supplied invalid paths
are checked on form validation.

Both collection inputs render indexed hidden values for the accepted entries
using the field's Blazor form name. Static SSR can show accepted tags and
available root choices. Tag editing and dependent lookups begin after activation.
Validate data from form posts in the application.

## Keyed lists

Supply a stable unique key and a meaningful item name. Use `ItemTemplate` to
display typed record content and `ItemActivated` to receive the current record,
key and name. With activation enabled, item templates contain passive content
inside the item's native button. A passive list can render interactive template
content whose keyboard behavior is managed by the application.

```razor
<BzsList TItem="Document" TKey="int"
         Items="_documents" ItemKey="document => document.Id"
         ItemName="document => document.Title" Label="Documents"
         Virtualization="_window" ItemActivated="OpenDocument">
    <ItemTemplate Context="document">
        <strong>@document.Title</strong>
        <span>@document.Kind</span>
    </ItemTemplate>
</BzsList>
```

Pass `null` for `Virtualization` to render the ordinary list. Changing it on
the same list preserves the active key. Use `BzsVirtualList<TItem,TKey>` when a
list always uses virtualisation. Its `Settings` parameter takes a
`BzsListVirtualization` value. Set the viewport height, item height and
overscan to fit the item template. Virtual items have a fixed height.

The virtual list renders a bounded local window. Home, End, the arrow keys
and page keys reach items outside that window in actionable lists. Enter
and Space activate the focused item. A refreshed object with the same key
keeps its identity. If a focused record is removed, the list moves focus to
the nearest remaining item or its empty viewport.

## Transfer records

Supply the full set of records and bind `TargetKeys` to the consumer-owned
chosen membership. The callback receives the next complete set of keys.
Each list renders its items in `Items` order.

```razor
<BzsTransfer TItem="Document" TKey="int"
             Items="_documents" ItemKey="document => document.Id"
             ItemName="document => document.Title"
             Virtualization="_window"
             @bind-TargetKeys="_chosenDocumentIds" />
```

An item action toggles selection. The Move buttons apply the selection in
their direction and report the result in a live status. Windowing and the
optional display `Filter` preserve selections by key. A move includes every
selected record on the relevant side, including records hidden by the filter.
Keys already in accepted membership are preserved when their records are
temporarily absent from `Items`. A declined move preserves the two memberships
and leaves the move button available for another attempt.
