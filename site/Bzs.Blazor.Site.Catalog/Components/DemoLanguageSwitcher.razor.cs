using Bzs.Blazor;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Bzs.Blazor.Site.Client.Components;

public partial class DemoLanguageSwitcher : ComponentBase
{
    private const string EnglishCulture = "en-US";
    private const string ChineseCulture = "zh-Hans";

    private static readonly IReadOnlyList<BzsSelectOption<string>> LanguageOptions =
    [
        new(EnglishCulture, "English"),
        new(ChineseCulture, "中文"),
    ];

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    /// <summary>
    /// Gets or sets whether culture changes reload the static host root before restoring the route.
    /// </summary>
    [Parameter]
    public bool UseStaticHostRootReload { get; set; }

    [Inject]
    private IJSRuntime JS { get; set; } = default!;

    private bool _isInteractive;
    private string? _pendingCulture;

    private string SelectedCulture => DemoCulture.IsEnglish(new Uri(Navigation.Uri))
        ? EnglishCulture
        : ChineseCulture;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            _isInteractive = true;
            StateHasChanged();
        }

        // Let the browser acknowledge the radio change before unloading
        // the document and closing its Interactive Server connection.
        if (_pendingCulture is { } culture)
        {
            _pendingCulture = null;
            var url = GetCultureUrl(culture);
            try
            {
                await using var module = await JS.InvokeAsync<IJSObjectReference>(
                    "import", "./_content/Bzs.Blazor.Site.Catalog/Components/DemoLanguageSwitcher.razor.js");
                await module.InvokeVoidAsync("reload", url);
            }
            catch (JSDisconnectedException)
            {
                // The old document has already disconnected.
            }
            catch (JSException)
            {
                Navigation.NavigateTo(url, forceLoad: true);
            }
        }
    }

    private void ChangeCulture(string culture) => _pendingCulture = culture;

    private string GetCultureUrl(string culture)
    {
        var targetUrl = DemoCulture.WithCulture(new Uri(Navigation.Uri), culture);
        if (!UseStaticHostRootReload)
        {
            return targetUrl;
        }

        var baseUri = new Uri(Navigation.BaseUri);
        var reloadUrl = DemoCulture.WithCulture(baseUri, culture);
        var targetUri = new Uri(baseUri, targetUrl);
        var route = Navigation.ToBaseRelativePath(targetUri.ToString());
        return $"{reloadUrl}&route={Uri.EscapeDataString(route)}";
    }
}
