# DataGrid workflows

Bind `Query`, `Selection` and `Layout` independently. Each corresponding
change callback proposes a complete value. Assign it to the bound parameter
to accept the change. Keep the previous value to decline it.

## Combine filters

Column menus maintain one typed filter per column in `BzsGridQuery.Filters`.
For a rule editor or a preset, supply `FilterGroup` using
`BzsGridFilterGroup` with `BzsGridFilterJoin.All` (AND) or `Any` (OR).
Each non-empty group can contain typed filters and other groups. A column
can occur more than once in the same tree. The grid ANDs the resulting
expression with the menu filters and global search. Sort order applies
after filtering and before paging. Local ties retain their source order.

| Filter | Operators and values |
| --- | --- |
| Text | Contains, StartsWith, EndsWith, Equals, NotContains, IsEmpty and IsNotEmpty. Comparison values are trimmed. Matching uses the current culture and is case-insensitive by default. IsEmpty means a zero-length string. |
| Number | Equals, NotEquals, LessThan, LessThanOrEqual, GreaterThan and GreaterThanOrEqual. The operand is decimal. Numeric column values are converted to decimal and string column values are parsed with the current culture. |
| Date | The same six comparisons as Number. DateTime and DateTimeOffset use their calendar date. String column values are parsed using the current culture. |
| Boolean | Exact equality with a Boolean value. |
| Choice | Any of the supplied trimmed values, using case-sensitive current-culture text equality. |

A missing value fails each leaf, including NotContains, NotEquals and
IsEmpty. Empty text is a value. Global search matches a case-insensitive
current-culture substring in any searchable column, including hidden ones.

A provider receives the immutable tree in `BzsDataGridRequest.FilterGroup`.
Declare a matching `FilterKind` on each referenced column. Translate the
tree to the data store's predicates or call `Matches` with a function that
returns each row's typed value for a column key. Apply the same search, sorts
and paging before reporting the result. Use a stable tie-breaker across
provider pages.

When an application applies or clears its own preset, it can replace
`FilterGroup` and reset `Page` to 1 in a single query value. Grid commands
for search, sorting and menu filters reset the page and carry the group
forward. **Clear all** proposes removing both sets of filters with the
same reset. A declined proposal keeps the previous rows and page visible.

## Select across pages

Give rows a stable, unique `ItemKey` and use multiple selection. With
`RangeSelection` enabled, click or press Space on a row checkbox to set
the anchor. Shift+click or Shift+Space on a second checkbox adds the
inclusive range in filtered and sorted order, in either direction.
Ordinary selection updates the anchor even if the application declines the
proposed keys. Moving to another page keeps the anchor. Changing search,
filters, sorts or the provider resets it. Select-all applies only to the
displayed page or virtual window and preserves off-page keys.

A provider that implements `IBzsDataGridRangeProvider<TItem>` resolves an
inclusive range using the supplied anchor and target keys. Ignore page and
window bounds and return every record between them in query order. A
range failure leaves the accepted selection visible, raises
`RangeSelectionFailed` and offers **Retry range**. Fresh row instances
with the same key still represent the selected records.

## Personalise and restore a view

Set `ReorderableColumns` and accept proposals through `LayoutChanged`.
Drag a column's move handle onto a peer header, or focus it and press Left
or Right. Arrow direction follows the text direction. Movement stays within a
contiguous run of visible columns with the same frozen position. Hidden
columns retain their slots and widths. Escape cancels an active drag.
The layout changes only after the application accepts the proposal.

`BzsGridViewSerializer` reads and writes separate JSON documents for
`BzsGridLayout` and `BzsGridQuery`. Save the two strings independently in
application-owned storage. Both use a `version` field, currently `1`.
Deserialization throws `JsonException` for unsupported versions, invalid
JSON or invalid setting values. Assign the restored value only after a
successful parse and any application validation. A layout can carry unknown
or removed keys. Those entries have no effect until a corresponding column
exists. New columns follow the stored order in declaration order and use
their declared defaults. Validate or migrate saved queries against the
current sort and filter definitions before assigning them.

## Virtualise a query

Supply `Virtualization` with a `BzsGridVirtualization` and a stable
`ItemKey`. The settings specify viewport height, fixed row height and
overscan on each edge. Size row templates and controls to fit. Expanded
detail templates require variable row heights and cannot share this mode.
The virtual viewport replaces the page controls. Search, filters and
sorts still apply to the full result. Changes to those criteria reset
scroll to the beginning. A collection update in the same query retains
the offset where it still fits.

A virtual provider receives `BzsDataGridRequest.Window` with a zero-based
`StartIndex` and a positive `Count`. Apply the search, filters and stable
sort order first. Return exactly the requested interval or the remaining
rows if the interval reaches the end. Supply a known total for every
window, including a zero result or an empty window beyond the end. Page
fields are used by paged requests. Observe cancellation when possible.
Only the current window can replace the displayed records. On failure the
grid keeps the last successful window and offers retry of the failed request.
Scrolling to another window starts a new request at that location.

## Navigate and copy cells

Set `KeyboardNavigation` for a table with a cell tab stop. Use arrows to
move between column headers and data cells. Home and End move to the edges
of the current row. Focus stays in place at a boundary. Tab still reaches
buttons, checkboxes and editors. Ctrl+C or Command+C copies the focused
data cell's displayed text and reports the clipboard outcome. Native text
selection and editing shortcuts take precedence.

## Export CSV

`ShowCsvExport` lists the included columns and offers **Current page**,
or **Current window** for a virtual grid. **All query results** is available
for local grids and providers that support full-query export. Export uses
visible columns in accepted layout order, the displayed sort order
and the displayed query in provider mode. Typed columns use their display
format. Set `ExportTextSelector` for templates that need custom text.
Template-only columns without a selector are omitted.

Applications can call `ExportCsvAsync` directly and handle the returned
CSV. Implement `IBzsDataGridExportProvider<TItem>` to stream the complete
filtered and ordered provider result without page or window bounds. The
grid buffers the file and starts the download only after the export
completes. An empty result exports the column headers. An error raises
`CsvExportFailed` for toolbar downloads and leaves the current view
available for retry.

CSV uses comma delimiters, doubled quotes within quoted fields, and CRLF
record separators. Empty values appear as empty quoted fields. Browser
downloads are UTF-8 with a BOM. A leading apostrophe is added to fields
starting with a tab, carriage return, line feed, or with `=`, `+`, `-`
or `@` after leading whitespace. This treats formula-like text as a
literal in common spreadsheets and changes the exported value, including
negative numeric text.

## Migrate existing DataGrid settings

| Earlier parameters | Controlled value |
| --- | --- |
| Page, page size, search text, filters and sorts with separate callbacks | `Query` and `QueryChanged` |
| Selection mode, selected item and selected items | `Selection` and `SelectionChanged` |
| Column order, user widths, hidden columns and pinned positions | `Layout` and `LayoutChanged`. Keep defaults on the column declarations. |
| `BzsDataGridDensity.Compact` and `BzsDataGridDensity.Comfortable` | `BzsDensity.Compact` and `BzsDensity.Comfortable` |

Omit the grid's `Density` to inherit the surrounding density, including
the default that follows the primary pointer. A density override applies
to the grid and row actions. The toolbar follows the surrounding
material, with an optional `ToolbarMaterial` override. Rows and editors
use solid surfaces and still inherit themed colours. Keep drafts and
validation state in the application or the editor's `EditContext`. A theme
change can update the grid in place while preserving keyed rows and focus.
