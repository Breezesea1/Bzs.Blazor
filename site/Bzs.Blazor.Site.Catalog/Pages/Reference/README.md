# Component reference destinations

The two hosts share the [component directory](ReferenceDirectory.cs), the
[reference page](ComponentReference.razor) and the route for
`components/{Slug}`. The index links to every public Razor component. The Icon
workbench retains its dedicated [page](../IconReference.razor) and route.

## Add a component

1. Choose its group in `ReferenceDirectory.*.cs`. Add one `Entry<TExample>` with the
   public component type, base-relative slug, source folder, group destination
   and a related slug. The folder must match the component's source directory.
   Use pairs of Chinese and English text for the name, setting, use case,
   parameter guidance and keyboard behavior. Do not register another route or
   duplicate the entry in the sidebar.
2. Add `Examples/<Name>Example.razor`. Its real Razor source is compiled into
   the catalog and embedded for copying. The example inherits
   [ReferenceExample](ReferenceExample.cs). Use `L("中文", "English")` for labels,
   bind `Alternate` to a meaningful setting, and give visitors an observable
   result. Keep local state independent of the surrounding page.
3. Use leading `@using` and `@inject` directives and one optional trailing
   `@code {` block. [ReferenceEntry](ReferenceEntry.cs) supplies the matching
   package imports, selected material and color mode, and local definitions
   of the active language and setting. Keep external data, project-specific
   helpers and page-only anchors out of the snippet.
4. Confirm the source and related links work from both hosts. Check focus,
   accessible names, keyboard interaction, inactive states and reflow. A
   component that relies on an enclosing layout must include it in its example.

## Verify

`ReferenceInventoryTests` compares the 0.7.0 inventory and every public
component from both assemblies with registered routes. The catalog browser
checks open direct URLs and follow the links in both languages. The local
release script compiles light and dark examples from their actual source
against temporary NuGet packages. See the
[inventory runbook](../../../../../docs/verification/catalog-inventory.md)
and [release script](../../../../../scripts/verify-release.ps1).
