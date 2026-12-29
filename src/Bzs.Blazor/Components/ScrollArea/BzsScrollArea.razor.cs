using Bzs.Blazor.Components.Structure;

namespace Bzs.Blazor;

/// <summary>Provides a named, keyboard-scrollable viewport with a bounded block size.</summary>
public sealed partial class BzsScrollArea : BzsComponentBase
{
    /// <summary>Names the region. An explicit aria-labelledby attribute takes precedence.</summary>
    [Parameter] public string? AccessibleName { get; set; }

    /// <summary>Contents of the scrollable region.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    private IReadOnlyDictionary<string, object> RootAttributes
    {
        get
        {
            var attributes = new Dictionary<string, object>(BuildAttributes("bzs-scroll-area"), StringComparer.OrdinalIgnoreCase)
            {
                ["role"] = "region",
                ["tabindex"] = "0",
            };
            if (!attributes.ContainsKey("aria-labelledby"))
            {
                if (!string.IsNullOrWhiteSpace(AccessibleName))
                {
                    attributes["aria-label"] = AccessibleName.Trim();
                }
                else
                {
                    attributes.TryAdd("aria-label", BzsStructureResources.Get("ScrollArea"));
                }
            }

            return attributes;
        }
    }
}
