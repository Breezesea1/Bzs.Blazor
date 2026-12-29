using Bunit;

namespace Bzs.Blazor.Tests;

public sealed class CollectionTreeSelectTests
{
    [Fact]
    public void BranchesNeverProposeValuesAndOnlyAnAcceptedLeafDeterminesThePath()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        string? accepted = null;
        var requests = new List<string?>();
        var field = context.Render<BzsTreeSelect>(parameters => parameters
            .Add(control => control.Label, "Shelf")
            .Add(control => control.Nodes, Choices("Notes"))
            .Add(control => control.Value, accepted)
            .Add(control => control.ValueExpression, () => accepted)
            .Add(control => control.ValueChanged, (string? id) => requests.Add(id)));

        field.Find("button[aria-haspopup=dialog]").Click();
        field.Find("[role=treeitem][aria-label=Studio]").Click();
        field.Find("[role=treeitem][aria-label=Review]").Click();
        field.Find("[role=treeitem][aria-label=Locked]").Click();
        Assert.Empty(requests);
        field.Find("[role=treeitem][aria-label=Notes]").Click();
        Assert.Equal("notes", Assert.Single(requests));
        Assert.Equal(string.Empty, field.Find("input[type=hidden]").GetAttribute("value") ?? "");
        Assert.Equal("false", field.Find("button[aria-haspopup=dialog]").GetAttribute("aria-expanded"));

        accepted = requests[0];
        field.Render(parameters => parameters
            .Add(control => control.Value, accepted)
            .Add(control => control.Nodes, Choices("Updated notes")));
        Assert.Contains("Studio / Review / Updated notes", field.Find("button[aria-haspopup=dialog]").TextContent);
        Assert.Equal("notes", field.Find("input[type=hidden]").GetAttribute("value"));
        field.Find("button[aria-haspopup=dialog]").Click();
        Assert.Equal("true", field.Find("[role=treeitem][aria-label=Studio]").GetAttribute("aria-expanded"));
        Assert.Equal("true", field.Find("[role=treeitem][aria-label=Review]").GetAttribute("aria-expanded"));
        Assert.Equal("0", field.Find("[role=treeitem][aria-label='Updated notes']").GetAttribute("tabindex"));
    }

    private static IReadOnlyList<BzsTreeNode> Choices(string label) =>
    [
        new("studio", "Studio", [new("review", "Review", [new("locked", "Locked", Disabled: true), new("notes", label)])]),
    ];
}
