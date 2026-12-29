namespace Bzs.Blazor;

/// <summary>Renders a semantic heading or paragraph on the shared type scale.</summary>
public sealed partial class BzsTypography : BzsComponentBase
{
    /// <summary>Heading level from 1 through 6. Omit to render a paragraph.</summary>
    [Parameter] public int? HeadingLevel { get; set; }

    /// <summary>Uses the smaller, muted treatment for a paragraph.</summary>
    [Parameter] public bool Supporting { get; set; }

    /// <summary>The inline content of the heading or paragraph.</summary>
    [Parameter, EditorRequired] public RenderFragment? ChildContent { get; set; }

    private IReadOnlyDictionary<string, object> RootAttributes => BuildAttributes(
        HeadingLevel is null && Supporting ? "bzs-typography bzs-typography--supporting" : "bzs-typography");

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        if (HeadingLevel is < 1 or > 6)
        {
            throw new ArgumentOutOfRangeException(nameof(HeadingLevel), HeadingLevel, "Heading level must be between 1 and 6.");
        }
    }
}
