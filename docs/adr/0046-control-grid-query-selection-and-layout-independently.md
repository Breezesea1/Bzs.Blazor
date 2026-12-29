# Control grid query, selection and layout independently

The redesigned DataGrid exposes the Grid Query, Grid Selection and Grid
Layout as independently controlled values. A simple grid needs only data
and typed columns. Applications can opt into each responsibility separately.

## Trade-offs

In 0.7.0 a change to page size can request a reset to the first page and
then a new page size through two callbacks. The application has to keep
both changes together. A single value for every grid setting would couple
unrelated actions such as resizing a column and accepting a search.

Group search, filters, ordered sorts and paging in the Grid Query. Allow
the application to accept or decline that change as a unit. The same
application can persist a Grid Layout without serialising selected records,
or change the visible page while retaining selections on other pages.

## Consequences

- Retain [controlled state](0008-use-controlled-component-state-and-native-blazor-form-contracts.md)
  and [typed data providers](0026-use-feature-specific-typed-data-providers.md).
  The application owns accepted choices. The grid never mutates incoming
  collections.
- Keep the [Provider Request Lifecycle](0033-own-the-provider-request-lifecycle-in-one-module.md)
  responsible for supersession, failure retention and retry. Restoring column
  widths alone must not refetch an unchanged query.
- Document the old parameter and callback groups in the migration guide.
  Editing, grouping, virtualisation and templates remain separate concerns.
