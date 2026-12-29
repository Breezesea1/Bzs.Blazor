namespace Bzs.Blazor;

/// <summary>Groups related workspace content on a stable, padded surface.</summary>
public sealed partial class BzsPanel : BzsComponentBase
{
    private readonly string _titleId = $"bzs-panel-title-{Guid.NewGuid():N}";

    /// <summary>Visible heading that names the panel region.</summary>
    [Parameter] public string? Title { get; set; }

    /// <summary>Additional header content, or a custom heading when <see cref="Title"/> is omitted.</summary>
    [Parameter] public RenderFragment? HeaderContent { get; set; }

    /// <summary>Contents of the panel.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    private IReadOnlyDictionary<string, object> RootAttributes
    {
        get
        {
            var attributes = new Dictionary<string, object>(BuildAttributes("bzs-panel"), StringComparer.OrdinalIgnoreCase)
            {
                ["data-bzs-glass-layer"] = "raised",
            };
            if (!string.IsNullOrWhiteSpace(Title))
            {
                attributes.TryAdd("aria-labelledby", _titleId);
            }

            return attributes;
        }
    }
}
