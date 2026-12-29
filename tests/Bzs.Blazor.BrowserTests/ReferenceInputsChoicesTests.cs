using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

public sealed partial class ReferenceInputsTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CheckboxKeepsSelectionWhenReadOnly(bool chinese)
    {
        var (preview, setting) = await OpenExampleAsync("checkbox", chinese ? "复选框" : "Checkbox",
            chinese ? "将选择设为只读" : "Make the choice read-only", chinese);
        var checkbox = Named(preview, AriaRole.Checkbox, chinese ? "附上收据" : "Include a receipt");
        await checkbox.PressAsync("Space");
        await Expect(checkbox).ToBeCheckedAsync();
        var result = Result(preview, chinese ? "将附上收据" : "Receipt included");
        await Expect(result).ToBeVisibleAsync();

        await setting.ClickAsync();
        await Expect(checkbox).ToHaveAttributeAsync("aria-readonly", "true");
        await checkbox.PressAsync("Space");
        await Expect(checkbox).ToBeCheckedAsync();
        await Expect(result).ToBeVisibleAsync();
    }

    [Fact]
    public async Task ToggleRetainsPreferenceWhenDisabled()
    {
        var (preview, setting) = await OpenExampleAsync("toggle", "Toggle", "Disable the switch");
        var toggle = Named(preview, AriaRole.Switch, "Delivery notifications");
        await toggle.PressAsync("Space");
        await Expect(Result(preview, "Delivery notifications · On")).ToBeVisibleAsync();
        await setting.ClickAsync();
        await Expect(toggle).ToBeDisabledAsync();
        await Expect(toggle).ToBeCheckedAsync();
    }

    [Fact]
    public async Task RadioGroupCanUseSegmentsWithoutLosingSelection()
    {
        var (preview, setting) = await OpenExampleAsync("radio-group", "Radio group", "Use segmented options");
        var group = Named(preview, AriaRole.Radiogroup, "Fulfilment method");
        var pickup = group.GetByRole(AriaRole.Radio, new() { NameRegex = new Regex("Pickup$") });
        var delivery = group.GetByRole(AriaRole.Radio, new() { NameRegex = new Regex("Delivery$") });
        await pickup.PressAsync("ArrowRight");
        await Expect(delivery).ToBeCheckedAsync();
        await Expect(Result(preview, "Method · Delivery")).ToBeVisibleAsync();
        await setting.ClickAsync();
        await Expect(delivery).ToBeCheckedAsync();
        await Expect(Page.GetByRole(AriaRole.Region, new() { Name = "Interactive example" }).Locator("pre code"))
            .ToContainTextAsync("Alternate = true");
        await delivery.PressAsync("ArrowLeft");
        await Expect(Result(preview, "Method · Pickup")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task RatingChangesMaximumAndCanBeCleared()
    {
        var (preview, setting) = await OpenExampleAsync("rating", "Rating", "Use a three-point scale");
        await Named(preview, AriaRole.Radio, "2 of 5").PressAsync("Space");
        await Expect(Result(preview, "Rating · 2")).ToBeVisibleAsync();
        await setting.ClickAsync();
        await Expect(preview.GetByRole(AriaRole.Radio)).ToHaveCountAsync(3);
        await Expect(Named(preview, AriaRole.Radio, "2 of 3")).ToBeCheckedAsync();
        await Named(preview, AriaRole.Button, "Clear rating").PressAsync("Enter");
        await Expect(Result(preview, "Rating · Not rated")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task SelectOffersOptionalSearch()
    {
        var (preview, setting) = await OpenExampleAsync("select", "Select", "Enable search");
        var trigger = Named(preview, AriaRole.Combobox, "Office");
        await trigger.PressAsync("Enter");
        await Expect(preview.GetByRole(AriaRole.Searchbox)).ToHaveCountAsync(0);
        await Named(preview, AriaRole.Option, "Harbor").ClickAsync();
        await Expect(Result(preview, "Office · Harbor")).ToBeVisibleAsync();

        await setting.ClickAsync();
        await trigger.PressAsync("Enter");
        var search = Named(preview, AriaRole.Searchbox, "Find an office");
        await search.FillAsync("hill");
        await Expect(Named(preview, AriaRole.Option, "Harbor")).ToHaveCountAsync(0);
        await Named(preview, AriaRole.Option, "Hilltown").ClickAsync();
        await Expect(Result(preview, "Office · Hilltown")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task MultiSelectKeepsChoicesWhileFiltering()
    {
        var (preview, setting) = await OpenExampleAsync("multi-select", "Multi-select", "Enable topic search");
        var trigger = Named(preview, AriaRole.Combobox, "Topics");
        await trigger.PressAsync("Enter");
        await Named(preview, AriaRole.Option, "Design").ClickAsync();
        await Expect(Result(preview, "Topics · Design")).ToBeVisibleAsync();
        await trigger.PressAsync("Escape");

        await setting.ClickAsync();
        await trigger.PressAsync("Enter");
        var search = Named(preview, AriaRole.Searchbox, "Find a topic");
        await search.FillAsync("research");
        await Named(preview, AriaRole.Option, "Research").ClickAsync();
        await Expect(Result(preview, "Topics · Design, Research")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task AutocompleteCanWaitForTwoCharacters()
    {
        var (preview, setting) = await OpenExampleAsync("autocomplete", "Autocomplete", "Require two characters");
        var input = Named(preview, AriaRole.Combobox, "City");
        var harbor = Named(preview, AriaRole.Option, "Harbor");
        await input.FillAsync("h");
        await Expect(harbor).ToBeVisibleAsync();
        await input.PressAsync("ArrowDown");
        await input.PressAsync("Enter");
        await Expect(Result(preview, "City · Harbor")).ToBeVisibleAsync();

        await setting.ClickAsync();
        await input.FillAsync("p");
        await Expect(preview.GetByRole(AriaRole.Listbox)).ToHaveCountAsync(0);
        await input.FillAsync("pi");
        await Named(preview, AriaRole.Option, "Pinecrest").ClickAsync();
        await Expect(Result(preview, "City · Pinecrest")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task CascaderLoadsChoicesForTheSelectedBranch()
    {
        var (preview, setting) = await OpenExampleAsync("cascader", "Cascader", "Include mountain routes");
        var region = Named(preview, AriaRole.Combobox, "Region");
        var depot = Named(preview, AriaRole.Combobox, "Depot");
        await Expect(depot).ToBeDisabledAsync();
        await Expect(Named(region, AriaRole.Option, "Mountains")).ToHaveCountAsync(0);
        await region.SelectOptionAsync(new SelectOptionValue { Label = "Coast" });
        await Expect(depot).ToBeEnabledAsync();
        await depot.SelectOptionAsync(new SelectOptionValue { Label = "Harbor depot" });
        await Expect(Result(preview, "Route · Coast / Harbor depot")).ToBeVisibleAsync();

        await setting.ClickAsync();
        await region.SelectOptionAsync(new SelectOptionValue { Label = "Mountains" });
        await depot.SelectOptionAsync(new SelectOptionValue { Label = "Summit depot" });
        await Expect(Result(preview, "Route · Mountains / Summit depot")).ToBeVisibleAsync();

        await setting.ClickAsync();
        await Expect(depot).ToBeDisabledAsync();
        await Expect(Result(preview, "Route · None selected")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task TreeSelectIncludesOptionalArchiveAndRestoresFocus()
    {
        var (preview, setting) = await OpenExampleAsync("tree-select", "Tree select", "Include archived folders");
        var trigger = Named(preview, AriaRole.Button, "Project folder");
        var panel = Named(preview, AriaRole.Dialog, "Project folder");
        await trigger.PressAsync("Enter");
        await Expect(Named(panel, AriaRole.Treeitem, "Archive")).ToHaveCountAsync(0);
        var project = Named(panel, AriaRole.Treeitem, "Project");
        await Expect(project).ToBeFocusedAsync();
        await project.PressAsync("ArrowRight");
        await Expect(project).ToHaveAttributeAsync("aria-expanded", "true");
        await project.PressAsync("ArrowRight");
        var drafts = Named(panel, AriaRole.Treeitem, "Drafts");
        await Expect(drafts).ToBeFocusedAsync();
        await drafts.PressAsync("Enter");
        await Expect(trigger).ToBeFocusedAsync();
        await Expect(Result(preview, "Folder · Drafts")).ToBeVisibleAsync();

        await setting.ClickAsync();
        await Expect(setting).ToHaveAttributeAsync("aria-pressed", "true");
        await trigger.PressAsync("Enter");
        await Expect(drafts).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("End");
        await Expect(Named(panel, AriaRole.Treeitem, "Archive")).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Result(preview, "Folder · Archive")).ToBeVisibleAsync();
        await Expect(trigger).ToBeFocusedAsync();
    }

    [Fact]
    public async Task LateTreeSelectActivationKeepsTheUsersNewChoice()
    {
        var (preview, setting) = await OpenExampleAsync("tree-select", "Tree select", "Include archived folders");
        await setting.ClickAsync();
        await Expect(setting).ToHaveAttributeAsync("aria-pressed", "true");
        var trigger = Named(preview, AriaRole.Button, "Project folder");
        await trigger.PressAsync("Enter");
        var panel = Named(preview, AriaRole.Dialog, "Project folder");
        await Expect(Named(panel, AriaRole.Treeitem, "Project")).ToBeFocusedAsync();
        var archive = Named(panel, AriaRole.Treeitem, "Archive");

        // Reproduce a delayed interop call in the same turn as a user moving
        // focus. The server has not received the focus event yet.
        await archive.EvaluateAsync("""
            async target => {
                const activation = await import('/_content/Bzs.Blazor/Components/TreeSelect/BzsTreeSelect.razor.js');
                target.focus();
                activation.focusChoice(target.closest('[role="dialog"]'));
            }
            """);
        await Expect(archive).ToBeFocusedAsync(new() { Timeout = 3000 });
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Result(preview, "Folder · Archive")).ToBeVisibleAsync();
        await Expect(trigger).ToBeFocusedAsync();

        await trigger.PressAsync("Enter");
        await Expect(archive).ToBeFocusedAsync();
        await panel.EvaluateAsync("""
            async (panel, outside) => {
                const activation = await import('/_content/Bzs.Blazor/Components/TreeSelect/BzsTreeSelect.razor.js');
                outside.focus();
                activation.focusChoice(panel);
            }
            """, await setting.ElementHandleAsync());
        await Expect(setting).ToBeFocusedAsync(new() { Timeout = 3000 });
    }

    [Fact]
    public async Task TagInputAddsTypedAndSuggestedTags()
    {
        var (preview, setting) = await OpenExampleAsync("tag-input", "Tag input", "Offer topic suggestions");
        var input = Named(preview, AriaRole.Combobox, "Topics");
        await input.FillAsync("Planning");
        await input.PressAsync("Enter");
        await Expect(Result(preview, "Tags · Planning")).ToBeVisibleAsync();

        await setting.ClickAsync();
        await input.FillAsync("Des");
        await Named(preview, AriaRole.Option, "Design").ClickAsync();
        await Expect(Result(preview, "Tags · Planning, Design")).ToBeVisibleAsync();
        await Named(preview, AriaRole.Button, "Remove Planning").PressAsync("Enter");
        await Expect(Result(preview, "Tags · Design")).ToBeVisibleAsync();
    }
}
