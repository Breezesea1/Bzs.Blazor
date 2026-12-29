# Grouped stock, tree details and batch corrections

Open **Groups and batch corrections** (/scenarios/batch-details) in either
Demo Catalog host. The page is available in Simplified Chinese and English.
Its **Razor usage** section copies a complete component with the selected
summary measure. Add it to an interactive page in a .NET 10 application
with the core Bzs.Blazor package and `AddBzsBlazor()` registered.

## Move accepted data through all three views

- Give each record a stable `ItemKey`. Keep parent and child records in
  application-owned data. Pass the roots to `Items`, return children through
  `TreeChildren`, and use `RowAccessibleName` for the disclosure labels.
  Use the typed `DetailTemplate` with `ExpandedItemKeys` and
  `ExpandedItemKeysChanged`. Control branch expansion separately with
  `ExpandedTreeItemKeys` and `ExpandedTreeItemKeysChanged`.
- Give the summary grid the accepted flat records. Set `Grouping` with a
  typed key selector and display label selector. On the numeric column, set
  `Aggregate` to `Sum` or `Average` and supply an
  `AggregateValueSelector`. The group heading shows the count and aggregate
  for contributing records in the active local query, across pages.
- Enable batch mode through `BzsDataGridEditing<TItem>`. Supply an
  `EditorTemplate` for editable columns. Use the context's `InputId`,
  `ErrorId` and `ValueChanged` to connect the editor to the grid's labels,
  validation messages and draft. Use `Validate` for local checks.
  In `SaveBatchAsync`, return one `BzsDataGridBatchOutcome` per submitted
  key and replace accepted records in your data source. Return field
  errors with the column key. Conflicted and failed records stay in the
  pending list for revision and retry.

## Try the keyboard workflow

1. Tab to the stock hierarchy. Use Right to expand North station and enter
   its children. Tab to the Shelf A disclosure and press Enter to see
   record 102, location A-02, and 20 units. Close the detail with Space to
   keep focus on its disclosure, or use Left on the child row to return to
   its parent.
2. In the area summary, Tab to a group heading and press Enter or Space to
   expand it. North starts at 30 units across two records and South at 12
   units across two records. Choose **Average units** to see 15 and 6.
3. Focus the Units cell, press F2 or Enter, and stage edits for record 101
   to 12, record 102 to 4, and record 103 to 9. Save the batch. The grid
   accepts 101 and 103 and reports a conflict for 102 because Shelf A must
   reserve at least 6 units. North and South now total 32 and 14.
4. In Pending edits, activate **Revise edit for 102**. Focus moves to the
   invalid Units input, which describes the reserve rule. Set it to 24,
   stage the correction and save again. The last submission lists 102.
   North totals 36 and South totals 14, and reopening Shelf A shows 24.
