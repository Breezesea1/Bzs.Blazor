using Bunit;
using Bunit.JSInterop;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Bzs.Blazor.Tests;

public sealed class GridFlowKeyboardTests
{
    [Fact]
    public void OptInAddsAKeyboardEntryAndContextToTheNativeTable()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        var grid = context.Render<BzsDataGrid<int>>(p => p
            .Add(g => g.Items, new[] { 100 })
            .Add(g => g.Caption, "Invoices")
            .Add(g => g.KeyboardNavigation, true)
            .Add(g => g.ChildContent, (RenderFragment)(builder =>
            {
                builder.OpenComponent<BzsDataGridColumn<int>>(0);
                builder.AddComponentParameter(1, "Key", "amount");
                builder.AddComponentParameter(2, "Title", "Amount");
                builder.AddComponentParameter(3, "ValueSelector", (Func<int, object?>)(row => row));
                builder.CloseComponent();
            })));

        var table = grid.Find("table");
        var header = grid.Find("th[scope='col']");
        var cell = grid.Find("tbody td");
        Assert.Null(table.GetAttribute("role"));
        Assert.Equal("0", header.GetAttribute("tabindex"));
        Assert.Equal("-1", cell.GetAttribute("tabindex"));
        Assert.Equal(header.Id, cell.GetAttribute("headers"));
        Assert.Contains("Ctrl+C", grid.Find($"#{table.GetAttribute("aria-describedby")}").TextContent);
    }
}
