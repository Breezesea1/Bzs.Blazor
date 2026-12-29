namespace Bzs.Blazor;

/// <summary>Groups related actions and preserves their native order and interaction.</summary>
public sealed partial class BzsButtonGroup : BzsComponentBase
{
    /// <summary>The accessible name shared by the grouped commands.</summary>
    [Parameter, EditorRequired] public string? AccessibleName { get; set; }

    /// <summary>The buttons, links, or other commands in the group.</summary>
    [Parameter, EditorRequired] public RenderFragment? ChildContent { get; set; }

    private IReadOnlyDictionary<string, object> RootAttributes => BuildAttributes("bzs-button-group");

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        if (string.IsNullOrWhiteSpace(AccessibleName) || ChildContent is null)
        {
            throw new InvalidOperationException("BzsButtonGroup requires AccessibleName and ChildContent.");
        }
    }
}
