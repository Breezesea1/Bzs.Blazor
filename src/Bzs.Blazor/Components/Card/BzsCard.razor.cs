namespace Bzs.Blazor;

/// <summary>Groups an independent piece of content and its actions on an elevated surface.</summary>
public sealed partial class BzsCard : BzsComponentBase
{
    private readonly string _titleId = $"bzs-card-title-{Guid.NewGuid():N}";

    /// <summary>Visible heading that names the card.</summary>
    [Parameter] public string? Title { get; set; }

    /// <summary>Additional header content, or a custom heading when <see cref="Title"/> is omitted.</summary>
    [Parameter] public RenderFragment? HeaderContent { get; set; }

    /// <summary>Body of the card.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>Actions placed after the content in visual and keyboard order.</summary>
    [Parameter] public RenderFragment? Actions { get; set; }

    private IReadOnlyDictionary<string, object> RootAttributes
    {
        get
        {
            var attributes = new Dictionary<string, object>(BuildAttributes("bzs-card"), StringComparer.OrdinalIgnoreCase)
            {
                ["data-bzs-glass-layer"] = "elevated",
            };
            if (!string.IsNullOrWhiteSpace(Title))
            {
                attributes.TryAdd("aria-labelledby", _titleId);
            }

            return attributes;
        }
    }
}
