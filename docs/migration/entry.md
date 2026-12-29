# Text and file entry

Existing `@bind-Value` bindings, label associations, native `Name` overrides, and `EditContext` field expressions continue to work. Text, password, number, and multiline inputs propose edits through `ValueChanged`. A custom callback can decline an edit by retaining the supplied `Value`. The visible control returns to the supplied value after the edit event. `BzsTextInput` still defaults to committing on change, and `UpdateMode="BzsInputUpdateMode.Input"` commits as the user types.

All controls derived from `BzsInputBase<TValue>` expose `Size` with a default of `BzsSize.Medium`, plus optional `Shape`, `Material`, and `Density`. The direction of appearance inheritance is from the surrounding theme or scope to these local overrides. A focused glass entry field becomes more opaque and keeps the validation edge and keyboard focus ring. The password reveal command preserves the native input and uses a non-submit button. `BzsNumberInput<TValue>` keeps invariant serialization for the native number input and accepts a culture-formatted decimal as a fallback. `BzsTextArea` keeps line breaks in its value and native form post.

## File selection and drop

`BzsFileUpload` stages the whole batch before proposing a value. A batch that fails `Accept`, `MaximumFileCount`, `MaximumFileSize`, or `MaximumTotalSize` leaves the last accepted list in place, raises no `SelectionChanged` callback, and exposes the rejection through the existing field. An empty picker event leaves the accepted list and its validation unchanged. To recover from a rejected batch, select a valid batch, remove an accepted file, or clear the selection.

`Accept` checks case-insensitive filename extensions, exact MIME types, and MIME wildcards such as `image/*`. These checks use browser-supplied metadata. Any application receiving uploaded bytes should validate the bytes and apply its own limits. Use `FileTypeValidationMessage` to supply different field copy.

The component provides browser file handles to the consumer. It keeps the source element of each accepted batch while its files remain selected, so opening a fresh picker or rejecting a replacement does not invalidate those handles. The consumer opens streams and performs any upload. `SelectionChanged`, `FileRemoved`, and `Cleared` describe selection commands, and progress remains consumer-owned.

Wrap one `BzsFileUpload` in `BzsDropZone` to add an interactive drop target. The wrapped picker owns the label, disabled state, validation, value, and callbacks. Keyboard users use the same native file picker.

```razor
<BzsDropZone Label="Project attachments">
    <BzsFileUpload Label="Attachments"
                   @bind-Value="model.Files"
                   Multiple="true"
                   Accept=".pdf,.txt"
                   MaximumFileCount="3"
                   MaximumFileSize="5242880" />
</BzsDropZone>
```

## Mask and PIN

`BzsMaskedInput` accepts `0` for an ASCII digit, `A` for an ASCII letter, and `*` for either. Other characters are displayed as separators. A backslash escapes the following literal. `BzsPinInput` renders a single accessible text input with spaced digit positions and defaults to six digits. Configure `Length` for a different number of positions. Both controls preserve leading zeroes.

```razor
<BzsMaskedInput Label="Batch code" Mask="AA-0000" @bind-Value="model.BatchCode" />
<BzsPinInput Label="Confirmation PIN" Length="4" @bind-Value="model.Pin" Required="true" />
```

Typing or pasting proposes the accepted characters in slot order. The displayed mask formats `AB0123` as `AB-0123`, while the bound value is `AB0123`. Characters that cannot fill the current slot and characters beyond the last slot are discarded. Native selection and arrow keys move within the input. Backspace immediately after a separator deletes the preceding slot. A partial value remains available for correction, and an incomplete nonempty value makes its field invalid. An optional blank value is valid. A read-only value remains selectable and a disabled input stays inert.

The masked and PIN controls normalize values during interactive input. A native static form post sends the text shown or entered in the native input, so a static handler applies the same format rules before storing the value.
