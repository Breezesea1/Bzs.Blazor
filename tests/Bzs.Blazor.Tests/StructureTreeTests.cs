using Bunit;
using Microsoft.Extensions.DependencyInjection;

namespace Bzs.Blazor.Tests;

public sealed class StructureTreeTests
{
    [Fact]
    public void CurrentDestinationSurvivesRefreshAndOnlyAvailableLeavesRequestNavigation()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        var module = context.JSInterop.SetupModule("./_content/Bzs.Blazor/Components/TreeView/BzsTreeView.razor.js");
        module.SetupVoid("attach", _ => true).SetVoidResult();
        module.SetupVoid("detach", _ => true).SetVoidResult();
        var requested = new List<string>();
        var tree = context.Render<BzsTreeView>(parameters => parameters
            .Add(component => component.Nodes, Nodes("Notes"))
            .Add(component => component.ExpandedIds, new[] { "work", "restricted" })
            .Add(component => component.CurrentId, "minutes")
            .Add(component => component.CurrentIdChanged, (string id) => requested.Add(id)));

        tree.Find("[role='treeitem'][aria-label='Draft']").Click();
        var privateNotes = tree.Find("[role='treeitem'][aria-label='Private notes']");
        privateNotes.Click();
        Assert.Equal("-1", privateNotes.GetAttribute("tabindex"));
        tree.Find("[role='treeitem'][aria-label='Notes']").Click();
        Assert.Equal(["notes"], requested);
        Assert.Equal("Minutes", tree.Find("[aria-current='page']").GetAttribute("aria-label"));

        tree.Render(parameters => parameters.Add(component => component.Nodes, Nodes("Field notes")));
        Assert.Equal("Minutes", tree.Find("[aria-current='page']").GetAttribute("aria-label"));
        Assert.Single(tree.FindAll("[role='treeitem'][aria-label='Field notes']"));
    }

    private static IReadOnlyList<BzsTreeNode> Nodes(string notes) =>
    [
        new("work", "Workspace",
        [
            new("minutes", "Minutes"),
            new("draft", "Draft", Disabled: true),
            new("notes", notes),
            new("restricted", "Restricted", [new("private", "Private notes")], Disabled: true),
        ]),
    ];
}
