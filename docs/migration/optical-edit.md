# Edit a virtualized record through optical background loss

Open **Optical grid edit** at `/scenarios/optical-edit` in either Demo Catalog host, or open `/optical-grid` in the release package consumer. The catalog offers the journey in English and Simplified Chinese. The consumer runs the same workbench in Interactive Server.

1. Scroll the inspection grid to record **2048** and select its checkbox. Focus **Move Note column** and press Right Arrow. The Status column now precedes Note.
2. Activate **Edit record 2048**. Focus starts in Note. Open Status with Down Arrow, move to **Approved**, and press Enter.
3. Enter a short note such as `R` and submit with Enter while still in Note. The dialog stays open and associates the validation error with Note.
4. With Note still focused, press **Alt+L** to remove the Optical Background. **Remove optical background** offers the same action from the dialog. Verify that the draft, selected status, focus and error remain in place.
5. Correct Note and press Enter. Verify one accepted save, the updated cells, focus on **Edit record 2048**, the selected checkbox and the new column order. Repeat with **Glass surfaces** turned off before opening the editor. The dialog keeps a solid fill when the source is removed.

## Compose the workflow in an application

- Give `BzsDataGrid<TItem>` a durable `ItemKey` and configure its fixed-height window with `BzsGridVirtualization`. Give columns stable keys. Accept `SelectionChanged` and `LayoutChanged` independently through bindings, keeping both values when replacing the record collection.
- Place the grid and its application-owned `BzsDialog` under the same `BzsThemeScope` and `BzsOpticalBackground`. Keep the row's Edit button mounted as the dialog opener and set `InitialFocusSelector` to the first editable field. The dialog restores focus to its opener when it closes.
- Copy the row's values into a draft before opening. Bind `BzsTextInput` and `BzsSelect<TValue>` to the draft inside an `EditForm`. Publish field errors through its `EditContext` and `ValidationMessageStore`. On a valid save, replace the accepted record and refresh the selected item snapshot with the same key. Close the dialog after accepting the change. The example stores its records in the current component instance.
- Supply an explicit optical source, such as `BzsOpticalSource.Gradient(...)`. Set `Source` to `null` to simulate source loss while retaining the same dialog, form and field instances. Applying `BzsMaterial.Solid` through the scope changes the surface independently of the theme's colour scheme.

The journey removes the application's source, which works across browser engines and exercises the core fallback. With WebGL available, the dialog starts in Optical quality and falls back to the supported backdrop treatment. An engine without WebGL starts with its supported treatment. Forced-colour or reduced-transparency settings may use solid surfaces. Native GPU context loss and restoration depend on browser and device support, including availability of the `WEBGL_lose_context` extension for simulation.

See the [shared workbench source](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Components/OpticalEdit), [optical background guide](optics.md) and [DataGrid workflows](grid-workflows.md).
