using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Bzs.Blazor.Tests;

public sealed class CollectionListTests
{
    [Fact]
    public async Task VirtualListForwardsTheTypedItemNameTemplateAndAction()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        BzsListItemActivation<Record, int>? requested = null;
        var items = Enumerable.Range(1, 40).Select(index => new Record(index, $"File {index}")).ToArray();
        var render = context.Render<BzsVirtualList<Record, int>>(parameters => parameters
            .Add(list => list.Items, items)
            .Add(list => list.ItemKey, record => record.Id)
            .Add(list => list.ItemName, record => record.Name)
            .Add(list => list.Settings, new BzsListVirtualization(120, 30, 0))
            .Add(list => list.IsItemSelected, record => record.Id == 3)
            .Add(list => list.ItemTemplate, (RenderFragment<Record>)(record => builder => builder.AddContent(0, $"Document {record.Id}")))
            .Add(list => list.ItemActivated, (BzsListItemActivation<Record, int> value) => { requested = value; }));

        Assert.InRange(render.FindAll("li").Count, 4, 5);
        var action = render.Find("button[aria-label='File 3']");
        Assert.Equal("true", action.GetAttribute("aria-pressed"));
        Assert.Equal("Document 3", action.TextContent.Trim());
        await action.ClickAsync(new MouseEventArgs());
        Assert.Equal(new(3, items[2], "File 3"), requested);
    }

    [Fact]
    public async Task TemplatesAndActivationUseTheSameRecordKeyAcrossModesAndRefreshedInstances()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        var records = Enumerable.Range(1, 500).Select(index => new Record(index, $"File {index}")).ToArray();
        var activations = new List<BzsListItemActivation<Record, int>>();
        var render = context.Render<BzsList<Record, int>>(parameters => parameters
            .Add(list => list.Label, "Files")
            .Add(list => list.Items, records)
            .Add(list => list.ItemKey, record => record.Id)
            .Add(list => list.ItemName, record => record.Name)
            .Add(list => list.ItemTemplate, (RenderFragment<Record>)(record => builder => builder.AddContent(0, $"Document {record.Id}")))
            .Add(list => list.ItemActivated, (BzsListItemActivation<Record, int> activation) => activations.Add(activation)));

        Assert.Equal(500, render.FindAll("li").Count);
        await render.Find("button[aria-label='File 3']").ClickAsync(new MouseEventArgs());
        Assert.Equal(new(3, records[2], "File 3"), Assert.Single(activations));
        var refreshed = records.Select(record => record with { Name = $"Updated {record.Name}" }).ToArray();
        render.Render(parameters => parameters
            .Add(list => list.Items, refreshed)
            .Add(list => list.Virtualization, new BzsListVirtualization(viewportHeight: 120, itemHeight: 30, overscan: 2)));

        Assert.InRange(render.FindAll("li").Count, 4, 9);
        var focus = render.Find("button[tabindex='0']");
        Assert.Equal("Updated File 3", focus.GetAttribute("aria-label"));
        Assert.Equal("Document 3", focus.TextContent.Trim());
        await focus.ClickAsync(new MouseEventArgs());
        Assert.Same(refreshed[2], activations[1].Item);
        Assert.Equal(3, activations[1].Key);

        render.Render(parameters => parameters.Add(list => list.Items, Array.Empty<Record>()));
        Assert.Empty(render.FindAll("li"));
        Assert.Equal("No items available.", render.Find("[role=status]").TextContent.Trim());
    }

    private sealed record Record(int Id, string Name);
}
