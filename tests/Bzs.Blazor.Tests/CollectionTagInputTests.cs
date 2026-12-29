using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Bzs.Blazor.Tests;

public sealed class CollectionTagInputTests
{
    [Fact]
    public async Task KeyboardCommitsUniqueTagsAndKeepsDeclinedChangesOutOfTheAcceptedList()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        IReadOnlyList<string> accepted = new[] { "Review" };
        var original = accepted;
        var requests = new List<IReadOnlyList<string>>();
        var render = context.Render<BzsTagInput>(parameters => parameters
            .Add(input => input.Label, "Labels")
            .Add(input => input.Value, accepted)
            .Add(input => input.ValueExpression, () => accepted)
            .Add(input => input.ValueChanged, (IReadOnlyList<string> value) => requests.Add(value))
            .Add(input => input.Suggestions, new[] { "Review", "Ready" }));

        await render.Find("input[role=combobox]").InputAsync(new ChangeEventArgs { Value = "  review , Draft, DRAFT " });
        await render.Find("input[role=combobox]").KeyDownAsync(new KeyboardEventArgs { Key = "Enter" });
        Assert.Equal(new[] { "Review", "Draft" }, Assert.Single(requests));
        Assert.Equal(new[] { "Review" }, original);
        Assert.Single(render.FindAll("li"));
        Assert.Equal("Remove Review", render.Find("li button").GetAttribute("aria-label"));

        accepted = requests[0];
        render.Render(parameters => parameters.Add(input => input.Value, accepted));
        await render.Find("input[role=combobox]").InputAsync(new ChangeEventArgs { Value = "Rea" });
        await render.Find("input[role=combobox]").KeyDownAsync(new KeyboardEventArgs { Key = "ArrowDown" });
        var active = render.Find("input[role=combobox]").GetAttribute("aria-activedescendant");
        Assert.Equal("Ready", render.Find($"[id='{active}']").TextContent.Trim());
        await render.Find("input[role=combobox]").KeyDownAsync(new KeyboardEventArgs { Key = "Enter" });
        Assert.Equal(new[] { "Review", "Draft", "Ready" }, requests[1]);

        render.Find("button[aria-label='Remove Review']").Click();
        Assert.Equal(new[] { "Draft" }, requests[2]);
        Assert.Equal(2, render.FindAll("li").Count);
    }
}
