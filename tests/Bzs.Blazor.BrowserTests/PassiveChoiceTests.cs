using Bzs.Blazor.Demo.Client;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class PassiveChoiceTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task CheckboxMarkFollowsTheSubmittedValue()
    {
        BeginBrowserGateTest();
        var page = await OpenAsync(DemoCatalogDestinations.Feedback);
        var checkbox = page.GetByRole(AriaRole.Checkbox, new() { Name = "Confirm publishing" });

        await AssertCheckboxAsync(checkbox, "true");
        await checkbox.PressAsync("Space");
        await AssertCheckboxAsync(checkbox, null);
        await checkbox.PressAsync("Space");
        await AssertCheckboxAsync(checkbox, "true");
    }

    [Fact]
    public async Task SwitchThumbAndTextFollowTheSubmittedValue()
    {
        BeginBrowserGateTest();
        var page = await OpenAsync(DemoCatalogDestinations.Forms);
        var toggle = page.GetByRole(AriaRole.Switch, new() { Name = "Receive approval notifications" });
        var label = page.Locator("label").Filter(new() { Has = toggle });

        await AssertSwitchAsync(toggle, label, "true");
        await toggle.PressAsync("Space");
        await AssertSwitchAsync(toggle, label, null);
        await toggle.PressAsync("Space");
        await AssertSwitchAsync(toggle, label, "true");
    }

    [Theory]
    [InlineData("Publishing workflow", "Draft", "draft", "Published and archived", "published")]
    [InlineData("Publishing channel", "Website", "web", "Newsletter", "newsletter")]
    public async Task RadioSelectionFollowsTheSubmittedValue(
        string groupName, string firstLabel, string firstValue, string secondLabel, string secondValue)
    {
        BeginBrowserGateTest(groupName);
        var page = await OpenAsync(DemoCatalogDestinations.Feedback);
        var group = page.GetByRole(AriaRole.Radiogroup, new() { Name = groupName });
        var first = group.GetByRole(AriaRole.Radio, new() { Name = firstLabel });
        var second = group.GetByRole(AriaRole.Radio, new() { Name = secondLabel });

        await AssertRadioSelectionAsync(first, firstValue, firstLabel, secondLabel, group);
        await first.PressAsync("ArrowRight");
        await Expect(second).ToBeFocusedAsync();
        await AssertRadioSelectionAsync(second, secondValue, secondLabel, firstLabel, group);
        await second.PressAsync("ArrowLeft");
        await Expect(first).ToBeFocusedAsync();
        await AssertRadioSelectionAsync(first, firstValue, firstLabel, secondLabel, group);

        await page.EmulateMediaAsync(new() { ForcedColors = ForcedColors.Active });
        await first.PressAsync("ArrowRight");
        await Expect(second).ToBeFocusedAsync();
        Assert.Equal(secondValue, await ReadFormValueAsync(second));
        var selected = RadioLabel(group, secondLabel);
        var other = RadioLabel(group, firstLabel);
        await Expect(selected).ToHaveCSSAsync("outline-width", "2px");
        Assert.NotEqual(
            await other.EvaluateAsync<string>("label => getComputedStyle(label).backgroundColor"),
            await selected.EvaluateAsync<string>("label => getComputedStyle(label).backgroundColor"));
    }

    private async Task<IPage> OpenAsync(DemoCatalogDestination destination)
    {
        var page = await NewObservedPageAsync(new()
        {
            JavaScriptEnabled = false,
            ReducedMotion = ReducedMotion.Reduce,
        });
        await page.GotoAsync(server.Urls.To(destination, DemoDestinationUrls.English));
        return page;
    }

    private async Task AssertCheckboxAsync(ILocator checkbox, string? submitted)
    {
        await Expect(checkbox).ToBeCheckedAsync(new() { Checked = submitted is not null });
        Assert.Equal(submitted, await ReadFormValueAsync(checkbox));
        Assert.Equal(submitted is null ? "hidden" : "visible",
            await checkbox.EvaluateAsync<string>("input => getComputedStyle(input, '::before').visibility"));
    }

    private async Task AssertSwitchAsync(ILocator toggle, ILocator label, string? submitted)
    {
        var enabled = submitted is not null;
        Assert.Equal(submitted, await ReadFormValueAsync(toggle));
        var thumbAtEnd = await label.EvaluateAsync<bool>(
            """
            label => {
                const track = label.querySelector('[aria-hidden=true]');
                const bounds = track.getBoundingClientRect();
                const thumb = track.firstElementChild.getBoundingClientRect();
                return thumb.right - thumb.width / 2 > bounds.right - bounds.width / 2;
            }
            """);
        Assert.Equal(enabled, thumbAtEnd);
        await Expect(label.GetByText(enabled ? "True" : "False", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(label.GetByText(enabled ? "False" : "True", new() { Exact = true })).ToBeHiddenAsync();
        Assert.Equal(enabled, (await toggle.AriaSnapshotAsync()).Contains("[checked]", StringComparison.Ordinal));
    }

    private async Task AssertRadioSelectionAsync(
        ILocator radio, string submitted, string selectedLabel, string otherLabel, ILocator group)
    {
        await Expect(radio).ToBeCheckedAsync();
        Assert.Equal(submitted, await ReadFormValueAsync(radio));
        var selected = RadioLabel(group, selectedLabel);
        var other = RadioLabel(group, otherLabel);
        Assert.NotEqual("none", await selected.EvaluateAsync<string>("label => getComputedStyle(label).boxShadow"));
        await Expect(other).ToHaveCSSAsync("box-shadow", "none", new() { Timeout = 1_000 });
    }

    private static ILocator RadioLabel(ILocator group, string text) =>
        group.GetByText(text, new() { Exact = true }).Locator("..");

    private static Task<string?> ReadFormValueAsync(ILocator input) =>
        input.EvaluateAsync<string?>("input => new FormData(input.form).get(input.name)");
}
