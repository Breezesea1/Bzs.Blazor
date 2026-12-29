using Bunit;
using Microsoft.AspNetCore.Components.Web;

namespace Bzs.Blazor.Tests;

public sealed class CollectionTransferTests
{
    [Fact]
    public async Task AFilteredSelectionSurvivesRefreshAndDeclineThenMovesByKeyInEitherDirection()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        var items = new[] { new Record(1, "One"), new Record(2, "Two"), new Record(3, "Three") };
        var original = new[] { 3, 99 };
        IReadOnlyList<int> membership = original;
        var requests = new List<IReadOnlyList<int>>();
        var render = context.Render<BzsTransfer<Record, int>>(parameters => parameters
            .Add(transfer => transfer.Items, items)
            .Add(transfer => transfer.ItemKey, item => item.Id)
            .Add(transfer => transfer.ItemName, item => item.Name)
            .Add(transfer => transfer.TargetKeys, membership)
            .Add(transfer => transfer.TargetKeysChanged, (IReadOnlyList<int> keys) => requests.Add(keys)));

        await render.Find("button[aria-label='One']").ClickAsync(new MouseEventArgs());
        await render.Find("button[aria-label='Three']").ClickAsync(new MouseEventArgs());
        render.Render(parameters => parameters
            .Add(transfer => transfer.Items, items.Select(item => item with { Name = $"{item.Name} refreshed" }).ToArray())
            .Add(transfer => transfer.Filter, item => item.Id > 1));
        Assert.DoesNotContain("One refreshed", render.Markup);
        Assert.Equal("true", render.Find("button[aria-label='Three refreshed']").GetAttribute("aria-pressed"));
        await render.FindAll("button").Single(button => button.TextContent.Trim() == "Move to chosen").ClickAsync(new MouseEventArgs());
        Assert.Equal(new[] { 3, 99, 1 }, Assert.Single(requests));
        Assert.Equal(new[] { 3, 99 }, original);
        Assert.Contains("Transfer was declined.", render.Markup);

        membership = requests[0];
        render.Render(parameters => parameters
            .Add(transfer => transfer.TargetKeys, membership)
            .Add(transfer => transfer.Filter, (Func<Record, bool>?)null));
        Assert.Equal("false", render.Find("button[aria-label='One refreshed']").GetAttribute("aria-pressed"));
        Assert.Equal("true", render.Find("button[aria-label='Three refreshed']").GetAttribute("aria-pressed"));
        await render.FindAll("button").Single(button => button.TextContent.Trim() == "Move to available").ClickAsync(new MouseEventArgs());
        Assert.Equal(new[] { 99, 1 }, requests[1]);
        Assert.Equal(new[] { 3, 99, 1 }, membership);
    }

    private sealed record Record(int Id, string Name);
}
