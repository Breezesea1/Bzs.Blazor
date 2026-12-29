using Bunit;
using Microsoft.Extensions.DependencyInjection;

namespace Bzs.Blazor.Tests;

public sealed class StructureCommandTests
{
    [Fact]
    public void DockInvokesOnlyAvailableActionsWithTheirStableIdentity()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        var requests = new List<string>();
        var dock = context.Render<BzsDock>(parameters => parameters
            .Add(component => component.Actions, new BzsDockAction[]
            {
                new("commands", "Find commands", Shortcut: "Control+K Meta+K", Controls: "commands-dialog"),
                new("archive", "Archive", Disabled: true),
            })
            .Add(component => component.ActionInvoked, (string id) => requests.Add(id)));

        var find = dock.FindAll("button").Single(button => button.TextContent.Trim() == "Find commands");
        Assert.Equal("commands-dialog", find.GetAttribute("aria-controls"));
        Assert.Equal("Control+K Meta+K", find.GetAttribute("aria-keyshortcuts"));
        find.Click();
        var archive = dock.FindAll("button").Single(button => button.TextContent.Trim() == "Archive");
        Assert.True(archive.HasAttribute("disabled"));
        archive.Click();
        Assert.Equal(["commands"], requests);
    }

    [Fact]
    public async Task CommandRunsOnceWhileItsResultIsPendingAndTheCallerControlsClosure()
    {
        await using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        var finish = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var invoked = new List<string>();
        var changes = new List<bool>();
        var palette = context.Render<BzsCommandPalette>(parameters => parameters
            .Add(component => component.Open, true)
            .Add(component => component.OpenChanged, (bool open) => changes.Add(open))
            .Add(component => component.Commands, new BzsCommand[] { new("export", "Export log") })
            .Add(component => component.CommandInvoked, async (string id) =>
            {
                invoked.Add(id);
                await finish.Task;
            }));

        var option = palette.Find("[role='option']");
        var running = option.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());
        await palette.InvokeAsync(() => { });
        await palette.Find("[role='option']").ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());
        Assert.Equal(["export"], invoked);
        Assert.Empty(changes);

        finish.SetResult();
        await running;
        Assert.Equal([false], changes);
        Assert.NotNull(palette.Find("[role='dialog']"));
        Assert.True(palette.Instance.Open);
    }
}
