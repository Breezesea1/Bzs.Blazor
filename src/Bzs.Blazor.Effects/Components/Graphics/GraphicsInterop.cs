using System.Globalization;
using System.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Bzs.Blazor.Effects;

internal static class GraphicsInterop
{
    internal static string Number(double value) => value.ToString(CultureInfo.InvariantCulture);

    internal static async Task<bool> ActivateAsync(IJSRuntime javascript, ElementReference element, string component)
    {
        try
        {
            await using var module = await javascript.InvokeAsync<IJSObjectReference>(
                "import", $"./_content/Bzs.Blazor.Effects/Components/Graphics/{component}.razor.js");
            await module.InvokeVoidAsync("activate", element);
            return true;
        }
        catch (JSDisconnectedException)
        {
            return true;
        }
        catch (OperationCanceledException)
        {
            return true;
        }
        catch (JSException)
        {
            return false;
        }
    }
}

internal static class GraphicsMessages
{
    private static readonly ResourceManager Resources = new(
        "Bzs.Blazor.Effects.Components.Graphics.GraphicsMessages", typeof(GraphicsMessages).Assembly);

    internal static string Get(string key) => Resources.GetString(key)!;
}
