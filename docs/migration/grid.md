# Migrate to controlled DataGrid state

A read-only grid still needs only its data and typed columns. Use `Items` for a
local collection or `Provider` for asynchronous pages. Add a binding for each
part of the grid the application owns.

```razor
<BzsDataGrid Items="@orders">
    <BzsDataGridColumn TItem="Order" Key="number" Title="Order"
                       ValueSelector="order => order.Number" />
</BzsDataGrid>
```

## Replace the parameter groups

| Previous parameters and callbacks | Replacement |
| --- | --- |
| `Page`, `PageChanged`, `PageSize`, `PageSizeChanged` | `BzsGridQuery.Page` and `PageSize`, accepted together through `QueryChanged`. |
| `Sort`, `SortChanged`, `Sorts`, `SortsChanged` | `BzsGridQuery.Sorts` in priority order. For single-column sort, use a one-element list. `MultiSort` reveals the Add to sort command. |
| `Filters`, `FiltersChanged`, `SearchText`, `SearchTextChanged`, `ClientFiltering` | `BzsGridQuery.Filters` and `SearchText`. Local grids apply the supplied query to `Items`. Search uses the declared search selectors and field values across columns, independent of visibility. |
| `SelectionMode`, `SelectedItem`, `SelectedItemChanged`, `SelectedItems`, `SelectedItemsChanged` | `BzsGridSelection<TItem>.Mode` and `Items`, accepted through `SelectionChanged`. Supply `ItemKey` and the optional `ItemKeyComparer` as before. An empty list represents no selection in single mode. |
| `HiddenColumnKeys`, `HiddenColumnKeysChanged`, `ColumnResized` | Supply `BzsGridLayout` with keyed `BzsGridColumnLayout` overrides. Use `visible: false` for a hidden column and `width` for an accepted CSS pixel width. Accept proposals through `LayoutChanged`. |

`Width`, `Visible`, and `Sticky` on typed columns supply declaration defaults.
`BzsGridColumnLayout` can override each independently, including setting
`BzsDataGridColumnSticky.None` to unfreeze a column. `ResizableColumns`,
`ShowColumnChooser`, and `FreezableColumns` expose the corresponding commands.
`ColumnOrder` orders its known keys first, then the other columns follow in
declaration order. Unknown layout keys have no effect on rendering.

During the transition, a supplied grouped value took precedence over its
legacy group. Remove the old parameters and callbacks when moving to the
redesigned API. When migrating a saved query with both sort forms, use the
ordered list if it agrees with the saved single sort. Resolve differing
values in the application before creating the query.

## Accept or decline proposals

Use `@bind-Query`, `@bind-Selection`, and `@bind-Layout` for unconditional
acceptance. To enforce a policy, receive the proposed value and assign it only
after the application accepts it.

```razor
<BzsDataGrid Provider="@provider" ItemKey="order => order.Id"
             @bind-Query="query" @bind-Selection="selection"
             Layout="@layout" LayoutChanged="ApplyLayout"
             ResizableColumns="true" ShowColumnChooser="true" FreezableColumns="true">
    <BzsDataGridColumn TItem="Order" Key="number" Title="Order"
                       ValueSelector="order => order.Number" Sortable="true" />
</BzsDataGrid>

@code {
    private BzsGridQuery query = new();
    private BzsGridSelection<Order> selection = new(BzsDataGridSelectionMode.Multiple);
    private BzsGridLayout layout = new();

    private void ApplyLayout(BzsGridLayout proposed)
    {
        if (CanChangeLayout)
        {
            layout = proposed;
        }
    }
}
```

Search, filter, sort, and page-size commands propose page `1` with the new
value in the same callback. The local pager shows the last available page
when a result becomes smaller than the accepted page. A provider can return a
known total or explicit next-page availability. If a known total makes the
requested page invalid, `QueryChanged` proposes the last valid page while the
last accepted rows remain visible. `RefreshAsync`, retry, cancellation, and
`ProviderFailed` are part of the existing provider lifecycle.

Selection resolves records by key across pages and refreshes. A page selection
adds or removes the current rows while preserving selections on other pages.
The application can bind any one of the three values without configuring the
others.

## Migrate saved settings

Read older page, page-size, search, filter, and sort fields into one
`BzsGridQuery`. Convert your old hidden keys and pixel widths into overrides
by the column's stable `Key`. Keep declared CSS widths as column defaults.
Persist selected keys separately, then resolve them to records when
reconstructing a `BzsGridSelection<TItem>`.

The value constructors snapshot their incoming collections. Use your own
versioned application format for stored settings, including the type of each
filter. Apply a restored query, selection, or layout through its own binding
and use the current column keys when mapping saved settings.
