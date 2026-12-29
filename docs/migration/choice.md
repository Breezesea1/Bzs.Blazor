# Checkbox, switch, and radio choices

`BzsCheckbox`, `BzsToggle`, and `BzsRadioGroup<TValue>` still use native form
inputs. Existing `@bind-Value` bindings, labels, descriptions, validation,
field names, and read-only post values continue to work.

With explicit `Value`, `ValueChanged`, and `ValueExpression`, supply the new
`Value` when the application accepts the request. When it declines the
request, keep supplying the accepted value. The current check or selection
stays visible while the browser and form keep their accepted value.

```razor
<BzsRadioGroup TValue="string" Label="Workflow" Options="workflows"
               Variant="BzsRadioGroupVariant.Segmented"
               Value="model.Workflow" ValueExpression="() => model.Workflow"
               ValueChanged="ApplyWorkflow" />
```

With motion enabled, the switch thumb and segmented selection indicator
slide for 180 ms. A surrounding `BzsThemeScope` with `Motion="BzsMotion.Off"`
or the user's reduced-motion preference makes the accepted state immediate.
Keyboard focus and validation remain visible alongside the selection.

## Ratings

Bind `BzsRating` to an `int?` field. Values range from `1` through `Maximum`,
which defaults to `5`. An unset rating uses `null`. The editable control
offers a clear command whose label can be set with `ClearText`.

```razor
<EditForm Model="review" OnValidSubmit="SaveReview">
    <DataAnnotationsValidator />
    <BzsRating Label="Experience rating" Required="true" @bind-Value="review.Rating" />
    <BzsButton Type="BzsButtonType.Submit">Save review</BzsButton>
</EditForm>
```

Use `[Required]` on a nullable model property to validate an unset value
through the `EditContext`. Use `ReadOnly` to display a named result and
preserve its form value. `Disabled` leaves the current rating visible and
excludes it from native form submission.
