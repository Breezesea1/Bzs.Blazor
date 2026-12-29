namespace Bzs.Blazor;

/// <summary>Groups the labelled properties of a record in a description list.</summary>
public sealed partial class BzsDescriptions : BzsComponentBase
{
    /// <summary>Gets or sets the description items in their display order.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }
}
