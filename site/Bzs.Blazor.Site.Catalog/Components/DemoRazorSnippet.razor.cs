using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Bzs.Blazor.Site.Client.Components;

public sealed partial class DemoRazorSnippet : IAsyncDisposable
{
    private const string ModulePath = "./_content/Bzs.Blazor.Site.Catalog/Components/DemoRazorSnippet.razor.js";

    [Inject]
    private IJSRuntime JS { get; set; } = default!;

    [Parameter, EditorRequired]
    public string Code { get; set; } = string.Empty;

    [Parameter]
    public string Language { get; set; } = "Razor";

    private string CopyLabel => Language == "Razor"
        ? DemoText.ComponentReference.CopyRazor
        : (DemoCulture.IsChinese(System.Globalization.CultureInfo.CurrentUICulture.Name) ? "复制 " : "Copy ") + Language;

    private ElementReference _root;
    private Task<IJSObjectReference>? _moduleTask;
    private string? _initializationFailure;
    private bool _interactive;
    private bool _disposed;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

        try
        {
            _moduleTask = JS.InvokeAsync<IJSObjectReference>("import", ModulePath).AsTask();
            var module = await _moduleTask;
            if (_disposed)
            {
                return;
            }

            await module.InvokeVoidAsync("connect", _root);
            _interactive = true;
        }
        catch (Exception exception) when (exception is JSException
            || DemoJsInteropExceptions.IsTransientInitializationFailure(exception))
        {
            _initializationFailure = DemoText.ComponentReference.CopyUnavailable;
        }

        if (!_disposed)
        {
            StateHasChanged();
        }
    }

    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        if (_moduleTask is null)
        {
            return;
        }

        try
        {
            var module = await _moduleTask;
            try
            {
                await module.InvokeVoidAsync("disconnect", _root);
            }
            finally
            {
                await module.DisposeAsync();
            }
        }
        catch (Exception exception) when (exception is JSException or InvalidOperationException
            || DemoJsInteropExceptions.IsTransientDisposalFailure(exception))
        {
        }
    }
}
