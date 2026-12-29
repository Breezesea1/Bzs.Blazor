using Bzs.Blazor.Demo.Client;
using Microsoft.Playwright;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using static Microsoft.Playwright.Assertions;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class ResourceAssignmentServerBrowserTests(DemoServerFixture host) : ResourceAssignmentBrowserCases
{
    protected override DemoDestinationUrls Urls => host.Urls;

    [Fact]
    public async Task StaticResponseExplainsTheScenarioAndShowsTheInitialDraft()
    {
        BeginBrowserGateTest();
        var page = await NewObservedPageAsync(new() { JavaScriptEnabled = false });
        await page.GotoAsync(Urls.To(DemoCatalogDestinations.ResourceAssignment, DemoDestinationUrls.English));
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Resource assignment", Exact = true })).ToBeVisibleAsync();
        await Expect(page.GetByRole(AriaRole.Button, new() { Name = "Destination", Exact = true })).ToBeVisibleAsync();
        await Expect(page.GetByRole(AriaRole.Combobox, new() { Name = "Team", Exact = true })).ToBeDisabledAsync();
        await Expect(page.GetByRole(AriaRole.Button, new() { Name = "Accept assignment", Exact = true })).ToBeDisabledAsync();
        await Expect(page.GetByRole(AriaRole.Region, new() { Name = "Razor usage", Exact = true })
            .GetByLabel("Razor", new() { Exact = true })).ToBeVisibleAsync();
    }
}

[Collection(StandaloneWebAssemblyCollection.Name)]
public sealed class ResourceAssignmentStandaloneBrowserTests(StandaloneWebAssemblyFixture host) : ResourceAssignmentBrowserCases
{
    protected override DemoDestinationUrls Urls => host.Urls;
}

public abstract class ResourceAssignmentBrowserCases : BrowserGatePageTest
{
    protected abstract DemoDestinationUrls Urls { get; }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SwitchingRegionDuringALookupRetainsOnlyTheCurrentChoices(bool chinese)
    {
        await OpenAsync(chinese);
        await ChooseDestinationAsync(chinese);

        var filters = Named(Page, AriaRole.Group, "Delivery filters", "交付筛选", chinese);
        var region = Named(filters, AriaRole.Combobox, "Region", "地区", chinese);
        var team = Named(filters, AriaRole.Combobox, "Team", "团队", chinese);
        var location = Named(filters, AriaRole.Combobox, "Location", "地点", chinese);
        var path = Named(Page, AriaRole.Status, "Accepted filter path", "已接受的筛选路径", chinese);
        await region.SelectOptionAsync("east");
        await team.SelectOptionAsync("planning");
        await location.SelectOptionAsync("pavilion");
        await Expect(path).ToHaveTextAsync(Copy("East / Planning / Pavilion", "东部 / 规划组 / 展馆", chinese));

        var hold = Named(Page, AriaRole.Checkbox, "Pause West lookup", "暂停西部查询", chinese);
        await hold.PressAsync("Space");
        await region.SelectOptionAsync("west");
        await Expect(Named(filters, AriaRole.Status, "", "", chinese))
            .ToHaveTextAsync(Copy("Loading choices…", "正在加载选项…", chinese));
        await Expect(team).ToBeDisabledAsync();
        await Expect(location).ToBeDisabledAsync();
        await Expect(path).ToHaveTextAsync(Copy("East / Planning / Pavilion", "东部 / 规划组 / 展馆", chinese));

        await region.SelectOptionAsync("north");
        await team.SelectOptionAsync("logistics");
        await location.SelectOptionAsync("depot");
        await Expect(path).ToHaveTextAsync(Copy("North / Logistics / Depot", "北部 / 后勤组 / 仓库", chinese));
        await hold.PressAsync("Space");
        await Expect(Named(Page, AriaRole.Status, "West lookup", "西部查询", chinese))
            .ToHaveTextAsync(Copy("West lookup returned.", "西部查询已返回。", chinese));
        await Expect(region).ToHaveValueAsync("north");
        await Expect(team).ToHaveValueAsync("logistics");
        await Expect(location).ToHaveValueAsync("depot");
        await Expect(team.GetByRole(AriaRole.Option)).ToHaveCountAsync(2);
        await Expect(location.GetByRole(AriaRole.Option)).ToHaveCountAsync(2);
        await Expect(path).ToHaveTextAsync(Copy("North / Logistics / Depot", "北部 / 后勤组 / 仓库", chinese));
        AssertNoUnexpectedBrowserErrors("assignment filter race");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DeclinedMoveAndInvalidFilePreserveWorkUntilTheExactAssignmentIsAccepted(bool chinese)
    {
        await OpenAsync(chinese);
        await ChooseDestinationAsync(chinese);
        var filters = Named(Page, AriaRole.Group, "Delivery filters", "交付筛选", chinese);
        await Named(filters, AriaRole.Combobox, "Region", "地区", chinese).SelectOptionAsync("east");
        await Named(filters, AriaRole.Combobox, "Team", "团队", chinese).SelectOptionAsync("planning");
        await Named(filters, AriaRole.Combobox, "Location", "地点", chinese).SelectOptionAsync("pavilion");

        var tag = Named(Page, AriaRole.Combobox, "Assignment tags", "分配标签", chinese);
        var review = Copy("Review", "待审核", chinese);
        await tag.FillAsync(Copy("Rev", "待审", chinese));
        await tag.PressAsync("ArrowDown");
        await Expect(Named(Page, AriaRole.Option, "Review", "待审核", chinese)).ToHaveAttributeAsync("aria-selected", "true");
        await tag.PressAsync("Enter");
        await Expect(tag).ToHaveValueAsync(string.Empty);
        await tag.FillAsync("temporary");
        await tag.PressAsync("Enter");
        await Named(Page, AriaRole.Button, "Remove temporary", "移除 temporary", chinese).PressAsync("Enter");
        await Expect(tag).ToBeFocusedAsync();
        var tags = Named(Page, AriaRole.List, "Tags", "标签", chinese);
        await Expect(tags.GetByRole(AriaRole.Listitem)).ToHaveCountAsync(1);
        await Expect(tags).ToContainTextAsync(review);

        var transfer = Named(Page, AriaRole.Group, "Assign records", "分配记录", chinese);
        var source = Named(transfer, AriaRole.Group, "Available records", "可用记录", chinese);
        var target = Named(transfer, AriaRole.Group, "Chosen records", "已选记录", chinese);
        var move = Named(transfer, AriaRole.Button, "Move to chosen", "移至已选", chinese);
        var moveBack = Named(transfer, AriaRole.Button, "Move to available", "移至可用", chinese);
        var transferStatus = transfer.GetByRole(AriaRole.Status);
        await Record(source, "R-001").PressAsync("Space");
        await Expect(Record(source, "R-001")).ToHaveAttributeAsync("aria-pressed", "true");
        await Record(source, "R-001").PressAsync("End");
        await Expect(Record(source, "R-080")).ToBeFocusedAsync();
        await Record(source, "R-080").PressAsync("Space");
        await Expect(source).ToHaveAccessibleDescriptionAsync(Copy("2 selected", "已选中 2 项", chinese));
        await Record(target, "R-081").PressAsync("End");
        await Expect(Record(target, "R-160")).ToBeFocusedAsync();
        await Record(target, "R-160").PressAsync("Space");

        var zone = Named(Page, AriaRole.Group, "Attachment drop zone", "附件拖放区", chinese);
        var input = zone.GetByLabel(Copy("Attachment", "附件", chinese)).And(zone.Locator("input[type=file]"));
        await input.FocusAsync();
        var chooser = await Page.RunAndWaitForFileChooserAsync(() => Page.Keyboard.PressAsync("Enter"));
        await chooser.SetFilesAsync(new FilePayload { Name = "plan.txt", MimeType = "text/plain", Buffer = "notes"u8.ToArray() });
        var draftFiles = Named(Page, AriaRole.List, "Draft attachments", "草稿附件", chinese);
        await Expect(draftFiles).ToContainTextAsync("plan.txt");

        await Named(Page, AriaRole.Checkbox, "Decline next transfer", "拒绝下次转移", chinese).PressAsync("Space");
        await move.PressAsync("Enter");
        await Expect(transferStatus).ToHaveTextAsync(Copy("Transfer was declined.", "转移未获接受。", chinese));
        await Expect(move).ToBeFocusedAsync();
        await Expect(source).ToHaveAccessibleDescriptionAsync(Copy("2 selected", "已选中 2 项", chinese));
        await Expect(draftFiles).ToContainTextAsync("plan.txt");

        var submit = Named(Page, AriaRole.Button, "Accept assignment", "接受分配", chinese);
        var status = Named(Page, AriaRole.Status, "Submission status", "提交状态", chinese);
        var result = Named(Page, AriaRole.Region, "Accepted assignment", "已接受的分配", chinese);
        await submit.PressAsync("Enter");
        await Expect(status).ToHaveTextAsync(Copy("Assignment accepted.", "分配已接受。", chinese));
        await Expect(result).ToContainTextAsync("ops-field-riverside");
        await Expect(result).ToContainTextAsync("east / planning / pavilion");
        await Expect(result).ToContainTextAsync(review);
        await Expect(result).ToContainTextAsync("plan.txt");
        await AssertRecordIdsAsync(Enumerable.Range(81, 80).Select(RecordId), 80, open: true);

        await move.PressAsync("Space");
        await Expect(transferStatus).ToHaveTextAsync(Copy("Moved 2 items to Chosen records.", "已转移 2 项至已选记录。", chinese));
        await moveBack.PressAsync("Enter");
        await Expect(transferStatus).ToHaveTextAsync(Copy("Moved 1 item to Available records.", "已转移 1 项至可用记录。", chinese));

        await input.SetInputFilesAsync(new FilePayload { Name = "oversized.txt", MimeType = "text/plain", Buffer = new byte[1025] });
        await Expect(input).ToHaveAccessibleDescriptionAsync(new Regex(
            Copy("Each file must be no larger than 1024 bytes", "每个文件不得大于 1024 字节", chinese)));
        await input.SetInputFilesAsync(new FilePayload { Name = "image.png", MimeType = "image/png", Buffer = [1] });
        await Expect(input).ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(input).ToHaveAccessibleDescriptionAsync(new Regex(
            Copy("Choose files of a supported type", "请选择受支持的文件类型", chinese)));
        await submit.PressAsync("Enter");
        await Expect(status).ToHaveTextAsync(Copy("Correct the highlighted fields and submit again.", "请更正有提示的字段，然后重新提交。", chinese));
        await Expect(draftFiles).ToContainTextAsync("plan.txt");
        await Expect(tags).ToContainTextAsync(review);
        await AssertRecordIdsAsync(Enumerable.Range(81, 80).Select(RecordId), 80, open: false);

        await EntryFileBrowserTests.DropAsync(zone, "manifest.txt");
        await Expect(input).Not.ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(draftFiles).ToContainTextAsync("manifest.txt");
        await submit.PressAsync("Enter");
        await Expect(status).ToHaveTextAsync(Copy("Assignment accepted.", "分配已接受。", chinese));
        await Expect(result).ToContainTextAsync("ops-field-riverside");
        await Expect(result).ToContainTextAsync("east / planning / pavilion");
        await Expect(result).ToContainTextAsync(review);
        await Expect(result).ToContainTextAsync(Copy("manifest.txt (5 bytes)", "manifest.txt（5 字节）", chinese));
        await Expect(result).Not.ToContainTextAsync("plan.txt");
        await AssertRecordIdsAsync(new[] { "R-001", "R-080" }.Concat(Enumerable.Range(81, 79).Select(RecordId)), 81, open: false);
        AssertNoUnexpectedBrowserErrors("resource assignment and recovery");

        ILocator Record(ILocator list, string id) => Named(list, AriaRole.Button, id, id, chinese);
        static string RecordId(int index) => $"R-{index:000}";

        async Task AssertRecordIdsAsync(IEnumerable<string> keys, int count, bool open)
        {
            var summary = result.GetByText(Copy($"Record IDs ({count})", $"记录标识（{count} 项）", chinese), new() { Exact = true });
            if (open) await summary.PressAsync("Enter");
            await Expect(result.GetByText(string.Join(", ", keys), new() { Exact = true })).ToBeVisibleAsync();
        }
    }

    [Fact]
    public async Task LanguageSwitchKeepsTheDestinationAndCopyReturnsTheCompleteLiveRazor()
    {
        await OpenAsync(chinese: false);
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        var language = Named(Page, AriaRole.Radiogroup, "Catalog language", "目录语言", false);
        await language.GetByText("中文", new() { Exact = true }).ClickAsync();
        await Expect(Page).ToHaveURLAsync(Urls.To(DemoCatalogDestinations.ResourceAssignment, DemoDestinationUrls.Chinese));
        await Expect(Page.Locator("html")).ToHaveAttributeAsync("lang", "zh-Hans");

        var usage = Named(Page, AriaRole.Region, "Razor usage", "Razor 用法", true);
        var source = await usage.GetByLabel("Razor", new() { Exact = true }).TextContentAsync();
        var original = await File.ReadAllTextAsync(Path.Combine(RepositoryLayout.Root, "samples", "Bzs.Blazor.Demo",
            "Bzs.Blazor.Demo.Catalog", "Components", "ResourceAssignmentForm.razor"));
        Assert.Equal(original.ReplaceLineEndings("\n"), source!.ReplaceLineEndings("\n"));

        var chromium = Page.Context.Browser?.BrowserType.Name == "chromium";
        if (chromium) await Page.Context.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
        var copy = Named(usage, AriaRole.Button, "Copy Razor", "复制 Razor", true);
        await Expect(copy).ToBeEnabledAsync();
        await copy.PressAsync("Enter");
        await Expect(usage.GetByRole(AriaRole.Status)).ToHaveTextAsync("已复制 Razor。");
        if (chromium)
        {
            var copied = await Page.EvaluateAsync<string>("() => navigator.clipboard.readText()");
            Assert.Equal(original.ReplaceLineEndings("\n"), copied.ReplaceLineEndings("\n"));
        }

        await Expect(Named(usage, AriaRole.Link, "Forms", "表单", true))
            .ToHaveAttributeAsync("href", new Regex("forms\\?culture=zh-Hans$"));
        AssertNoUnexpectedBrowserErrors("assignment language and Razor copy");
    }

    private async Task OpenAsync(bool chinese, [CallerMemberName] string test = "")
    {
        BeginBrowserGateTest(chinese ? DemoDestinationUrls.Chinese : DemoDestinationUrls.English, test);
        var url = Urls.To(DemoCatalogDestinations.ResourceAssignment,
            chinese ? DemoDestinationUrls.Chinese : DemoDestinationUrls.English);
        await Page.GotoAsync(url);
        await Expect(Named(Page, AriaRole.Heading, "Resource assignment", "资源分配", chinese)).ToBeVisibleAsync();
        await Expect(Named(Page, AriaRole.Button, "Accept assignment", "接受分配", chinese))
            .ToBeEnabledAsync(new() { Timeout = 10000 });
        await Expect(Page).ToHaveURLAsync(url);
    }

    private async Task ChooseDestinationAsync(bool chinese)
    {
        var trigger = Named(Page, AriaRole.Button, "Destination", "目标位置", chinese);
        await trigger.PressAsync("Enter");
        var tree = Named(Page, AriaRole.Tree, "Destination", "目标位置", chinese);
        var operations = Named(tree, AriaRole.Treeitem, "Operations", "运营部", chinese);
        await Expect(operations).ToBeFocusedAsync();
        await operations.PressAsync("ArrowRight");
        await Expect(operations).ToHaveAttributeAsync("aria-expanded", "true");
        await operations.PressAsync("ArrowRight");
        var sites = Named(tree, AriaRole.Treeitem, "Field sites", "外勤站点", chinese);
        await Expect(sites).ToBeFocusedAsync();
        await sites.PressAsync("ArrowRight");
        await Expect(sites).ToHaveAttributeAsync("aria-expanded", "true");
        await sites.PressAsync("ArrowRight");
        var riverside = Named(tree, AriaRole.Treeitem, "Riverside", "河畔站", chinese);
        await Expect(riverside).ToBeFocusedAsync();
        await riverside.PressAsync("Enter");
        await Expect(trigger).ToBeFocusedAsync();
        await Expect(trigger).ToContainTextAsync(Copy("Operations / Field sites / Riverside", "运营部 / 外勤站点 / 河畔站", chinese));
    }

    private static ILocator Named(IPage page, AriaRole role, string english, string chinese, bool localized) =>
        page.GetByRole(role, new() { Name = Copy(english, chinese, localized), Exact = true });

    private static ILocator Named(ILocator within, AriaRole role, string english, string chinese, bool localized) =>
        within.GetByRole(role, new() { Name = Copy(english, chinese, localized), Exact = true });

    private static string Copy(string english, string chinese, bool localized) => localized ? chinese : english;
}
