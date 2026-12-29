# DataGrid editing, grouping, and tree details

Existing read-only grids keep their data and column parameters. Enable editing with `Editing`, provide a stable `ItemKey`, and add an `EditorTemplate` to each editable column. The template receives a draft initialized by the column's `ValueSelector`. A template-only column starts with an empty draft unless it supplies a selector as well.

```razor
<BzsDataGrid TItem="Invoice" Items="_invoices" ItemKey="row => row.Id"
             KeyboardNavigation="true" Editing="_editing">
    <BzsDataGridColumn TItem="Invoice" Key="name" Title="Name" ValueSelector="row => row.Name">
        <EditorTemplate Context="editor">
            <input id="@editor.InputId" value="@editor.Value"
                   aria-invalid="@(editor.ErrorId is not null ? "true" : null)"
                   aria-describedby="@editor.ErrorId" disabled="@editor.Busy"
                   @oninput="args => editor.ValueChanged.InvokeAsync(args.Value)" />
        </EditorTemplate>
    </BzsDataGridColumn>
</BzsDataGrid>
```

The grid supplies the label and error message. Apply `InputId` to the focusable editor and use `ErrorId` for `aria-describedby` and `aria-invalid`. Send changes through `ValueChanged`. Keep values in the draft independent of mutable fields on the original record. The editor region sits below the table so row height stays stable, including in a fixed-height virtual window.

With `KeyboardNavigation`, press F2 or Enter on an editable cell. The Edit button also works with standard Tab and activation keys. Save returns to the initiating cell when it is still rendered. Escape or Cancel restores the original grid value and focus. A failed validation focuses its first affected input. A row-level error is announced in the editor region and keeps Save available for retry. If the original column or row has left the view, focus moves to a visible grid entry point.

## Accept a cell or row change

`BzsDataGridEditing<TItem>.Mode` defaults to `Cell`, which submits just the edited column. `Row` opens one editor for every enrolled column in the record, including enrolled columns hidden in the current layout. The first visible editable cell supplies the row's Edit button. Row mode validates and submits all editor values together as one `BzsDataGridEditChange<TItem>`.

`Validate` can inspect `ItemKey`, `OriginalItem` and `Values`. Return one `BzsDataGridEditError` per affected column and use a null column key for a row-wide message. Invalid drafts stay in the editor. `SaveAsync` receives only validated changes. Return `new BzsDataGridEditResult()` once the operation succeeds or return errors to keep the same draft open. A thrown save exception gives the user a localized retry message. Log or classify persistence errors in the application callback when you need more detail.

The application applies an accepted change with a replacement item collection or refreshes its provider. Notify the owning component when the save delegate changes its state. Use the supplied cancellation token in persistence calls. Cancelling an in-flight edit ignores any later response in the grid. The application owns transactions, version checks and any effects already accepted by its server.

## Review and save batches

In `Batch` mode use `SaveBatchAsync`. Stage validated edits, review changed values by key, and revise or discard each draft independently. The review persists as the accepted query or page changes. Disabling editing, changing mode, replacing the provider, or changing the key comparer clears pending drafts and cancels the current request.

Before submitting, the grid validates all staged rows again. Return one `BzsDataGridBatchOutcome` for each submitted key in any order. Use `Accepted` after persistence succeeds, `Conflict` when the record needs reconciliation, and `Failed` for a rejected operation that can be retried. Use field or row messages to tell the user how to proceed. Accepted rows leave the pending list immediately. A transport failure or absent or ambiguous outcome retains the affected drafts for retry. For operations where a response can be lost after persistence, use an idempotent application API or reconcile the server's result before applying the same change again.

Use `OriginalItem` for optimistic concurrency and the latest accepted server record to resolve a conflict. Users can revise a proposal with the suggested values or discard it and begin a fresh draft against the refreshed data. The application applies only successful outcomes to accepted rows. Save again to submit the outstanding drafts.

## Group totals

Set `Grouping` to a `BzsDataGridGrouping<TItem>` with a group key selector. Null forms a group with a localized label. Set `LabelSelector` for domain-specific labels and `InitiallyExpanded` to choose how new groups open. Group expansion stays with the group key across query changes. Enable built-in `Aggregate` and `AggregateValueSelector`, or add a `FooterTemplate`, on the columns that summarize each group.

- Local data is filtered and sorted before grouping. Groups follow the first occurrence of each key in the sorted data and preserve that order inside each group. Paging counts records. A group that spans pages repeats its heading, count and totals for the full filtered query. Groups without matching records disappear.
- A provider supplies the accepted page and group totals cover that page. Full-query provider aggregates require a domain-specific result outside the grid's page groups. The page's record order is preserved within each group.
- Group headings use variable-height rows and can be expanded or collapsed with a pointer or by activating the disclosure button. A fixed-height virtual grid needs a separate ungrouped view.

## Tree and detail views

Set `TreeChildren` to select each record's ordered children and bind `ExpandedTreeItemKeys`. Supply `ItemKey` values that are unique across roots and descendants. `DetailTemplate` receives the actual typed record at any level. Its `ExpandedItemKeys` binding remains independent of tree expansion, so a temporarily collapsed branch can retain its detail state. `RowAccessibleName` supplies meaningful labels for the disclosure buttons.

The accepted query, pagination and group aggregates apply to roots. Descendants follow their parent's visibility and the order given by `TreeChildren`. A provider supplies the complete subtrees for the roots it returns. Cross-page provider range selection uses a flat provider result. A local tree range follows the order of expanded branches, and the page selection control includes expanded descendants. CSV and footer summaries use the accepted roots.

Tree markup exposes branch state, depth and sibling position. On a focused row, Up and Down move through visible records. Right expands a branch or moves to its first child. Left collapses a branch or moves to its parent. Horizontal directions reverse in RTL. Home and End move to the first and last visible records. Enter or Space toggles a branch, and the separate detail button opens its typed template. Collapsing a branch with focus inside returns focus to the nearest visible ancestor. The scrollable viewport gives access to wide columns, and detail content wraps to the viewport width.
