using System.Runtime.CompilerServices;
using Bzs.Blazor.Demo.Client;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class CollectionServerBrowserTests(DemoServerFixture host) : CollectionBrowserCases
{
    protected override DemoDestinationUrls Urls => host.Urls;

    [Fact]
    public async Task FormsProvideUsefulCollectionMarkupBeforeInteractiveStartup()
    {
        BeginBrowserGateTest();
        var page = await NewObservedPageAsync(new() { JavaScriptEnabled = false });
        await page.GotoAsync(Urls.To(DemoCatalogDestinations.Forms, DemoDestinationUrls.English));
        await Expect(page.GetByRole(AriaRole.Combobox, new() { Name = "Tags to add", Exact = true })).ToBeVisibleAsync();
        await Expect(page.GetByRole(AriaRole.Combobox, new() { Name = "Region", Exact = true })
            .GetByText("West", new() { Exact = true })).ToHaveCountAsync(1);
        await Expect(page.GetByRole(AriaRole.Combobox, new() { Name = "Team", Exact = true })).ToBeDisabledAsync();
        var files = page.GetByRole(AriaRole.List, new() { Name = "Files", Exact = true });
        await Expect(files.GetByRole(AriaRole.Button, new() { Name = "File 001", Exact = true })).ToBeVisibleAsync();
        Assert.InRange(await files.GetByRole(AriaRole.Listitem).CountAsync(), 6, 11);
    }
}

[Collection(StandaloneWebAssemblyCollection.Name)]
public sealed class CollectionStandaloneBrowserTests(StandaloneWebAssemblyFixture host) : CollectionBrowserCases
{
    protected override DemoDestinationUrls Urls => host.Urls;
}

public abstract class CollectionBrowserCases : BrowserGatePageTest
{
    protected abstract DemoDestinationUrls Urls { get; }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TreeFieldReopensTheAcceptedPathAndReturnsFocusAfterCancelAndDecline(bool chinese)
    {
        var demo = await OpenAsync(chinese, "Project destination", "项目目标");
        var trigger = Named(demo, AriaRole.Button, "Destination file", "目标文件", chinese);
        var submit = Named(demo, AriaRole.Button, "Check file choice", "检查文件选择", chinese);
        var panel = Named(demo, AriaRole.Dialog, "Destination file", "目标文件", chinese);
        var tree = Named(panel, AriaRole.Tree, "Destination file", "目标文件", chinese);
        var studio = Named(tree, AriaRole.Treeitem, "Studio", "工作室", chinese);
        var review = Named(tree, AriaRole.Treeitem, "Review", "审核", chinese);
        var notes = Named(tree, AriaRole.Treeitem, "Notes", "笔记", chinese);
        var brief = Named(tree, AriaRole.Treeitem, "Brief", "简报", chinese);
        var result = demo.GetByTestId("collection-tree-result");
        var path = Copy("Studio / Review / Notes", "工作室 / 审核 / 笔记", chinese);

        await submit.PressAsync("Enter");
        await Expect(trigger).ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(trigger).ToHaveAccessibleDescriptionAsync(Copy("Choose a destination.", "请选择一个目标。", chinese));
        await trigger.PressAsync("Enter");
        await Expect(panel).ToHaveCSSAsync("color-scheme", "dark");
        await Expect(studio).ToBeFocusedAsync();
        await studio.PressAsync("ArrowRight");
        await Expect(studio).ToHaveAttributeAsync("aria-expanded", "true");
        await studio.PressAsync("ArrowRight");
        await Expect(review).ToBeFocusedAsync();
        await review.PressAsync("ArrowLeft");
        await Expect(studio).ToBeFocusedAsync();
        await studio.PressAsync("ArrowRight");
        await review.PressAsync("Enter");
        await Expect(review).ToHaveAttributeAsync("aria-expanded", "true");
        var locked = Named(tree, AriaRole.Treeitem, "Locked draft", "已锁定草稿", chinese);
        await Expect(locked).ToBeDisabledAsync();
        await locked.ClickAsync(new() { Force = true });
        await Expect(panel).ToBeVisibleAsync();
        await Expect(result).ToBeEmptyAsync();
        await review.PressAsync("ArrowRight");
        await Expect(notes).ToBeFocusedAsync();
        await notes.PressAsync("Enter");
        await Expect(trigger).ToBeFocusedAsync();
        await Expect(trigger).ToContainTextAsync(path);
        await Expect(demo.GetByRole(AriaRole.Alert)).ToHaveCountAsync(0);
        await submit.PressAsync("Enter");
        await Expect(result).ToHaveTextAsync(Copy("Accepted file id · notes", "已接受文件标识 · notes", chinese));

        await trigger.PressAsync("Space");
        await Expect(notes).ToBeFocusedAsync();
        await Expect(studio).ToHaveAttributeAsync("aria-expanded", "true");
        await Expect(review).ToHaveAttributeAsync("aria-expanded", "true");
        await notes.PressAsync("ArrowDown");
        await Expect(brief).ToBeFocusedAsync();
        await brief.PressAsync("Escape");
        await Expect(trigger).ToBeFocusedAsync();
        await Expect(trigger).ToContainTextAsync(path);
        await Expect(result).ToHaveTextAsync(Copy("Accepted file id · notes", "已接受文件标识 · notes", chinese));

        await Named(demo, AriaRole.Checkbox, "Keep accepted file", "保留已接受的文件", chinese).CheckAsync();
        await trigger.PressAsync("Enter");
        await Expect(notes).ToBeFocusedAsync();
        await brief.PressAsync("Enter");
        await Expect(result).ToHaveTextAsync(Copy("File change declined.", "文件变更未获接受。", chinese));
        await Expect(trigger).ToBeFocusedAsync();
        await Expect(trigger).ToContainTextAsync(path);
        await trigger.PressAsync("Enter");
        await Expect(notes).ToBeFocusedAsync();
        await Named(panel, AriaRole.Button, "Cancel choice", "取消选择", chinese).PressAsync("Space");
        await Expect(trigger).ToBeFocusedAsync();
        AssertNoUnexpectedBrowserErrors("tree selection");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TagsSupportKeyboardPasteDeclineAndRequiredValidation(bool chinese)
    {
        var demo = await OpenAsync(chinese, "Project tags", "项目标签");
        var input = Named(demo, AriaRole.Combobox, "Tags to add", "要添加的标签", chinese);
        var tags = Named(demo, AriaRole.List, "Tags", "标签", chinese);
        var draft = Copy("Draft", "草稿", chinese);
        var ready = Copy("Ready", "待发布", chinese);
        var pasted = Copy("Proof", "样稿", chinese);

        await input.FillAsync(draft);
        await input.PressAsync("Enter");
        await Expect(tags.GetByRole(AriaRole.Listitem)).ToHaveCountAsync(1);
        await Expect(input).ToHaveValueAsync(string.Empty);

        await input.FillAsync(Copy("Rea", "待发", chinese));
        await input.PressAsync("ArrowDown");
        var suggestion = demo.GetByRole(AriaRole.Option, new() { Name = ready, Selected = true, Exact = true });
        await Expect(suggestion).ToBeVisibleAsync();
        await Expect(input).ToHaveAttributeAsync("aria-activedescendant", (await suggestion.GetAttributeAsync("id"))!);
        await input.PressAsync("Enter");
        await Expect(tags.GetByRole(AriaRole.Listitem)).ToHaveCountAsync(2);
        await input.FillAsync(ready.ToLowerInvariant());
        await input.PressAsync("Enter");
        await Expect(input).ToHaveValueAsync(string.Empty);
        await Expect(tags.GetByRole(AriaRole.Listitem)).ToHaveCountAsync(2);

        await input.EvaluateAsync("""
            (element, text) => {
                const clipboardData = new DataTransfer();
                clipboardData.setData('text/plain', text);
                // Synthetic ClipboardEvent constructors can discard supplied data in Firefox.
                const event = new Event('paste', { bubbles: true, cancelable: true });
                Object.defineProperty(event, 'clipboardData', { value: clipboardData });
                element.dispatchEvent(event);
            }
            """, $" {draft.ToUpperInvariant()}, {pasted}\n{pasted.ToLowerInvariant()}");
        var removePasted = Named(tags, AriaRole.Button, $"Remove {pasted}", $"移除 {pasted}", chinese);
        await Expect(removePasted).ToBeVisibleAsync();
        await Expect(tags.GetByRole(AriaRole.Listitem)).ToHaveCountAsync(3);

        var hold = Named(demo, AriaRole.Checkbox, "Keep accepted tags", "保留已接受的标签", chinese);
        await hold.CheckAsync();
        await removePasted.PressAsync("Enter");
        await Expect(demo.GetByTestId("collection-tag-result")).ToHaveTextAsync(
            Copy("Tag change declined.", "标签变更未获接受。", chinese));
        await Expect(removePasted).ToBeVisibleAsync();
        await Expect(input).ToBeFocusedAsync();

        await hold.UncheckAsync();
        // Each removal returns focus to the entry. Wait for that round trip before the next key.
        await removePasted.PressAsync("Space");
        await Expect(tags.GetByRole(AriaRole.Listitem)).ToHaveCountAsync(2);
        await Expect(input).ToBeFocusedAsync();
        await Named(tags, AriaRole.Button, $"Remove {ready}", $"移除 {ready}", chinese).PressAsync("Enter");
        await Expect(tags.GetByRole(AriaRole.Listitem)).ToHaveCountAsync(1);
        await Expect(input).ToBeFocusedAsync();
        await Named(tags, AriaRole.Button, $"Remove {draft}", $"移除 {draft}", chinese).PressAsync("Enter");
        await Expect(tags.GetByRole(AriaRole.Listitem)).ToHaveCountAsync(0);
        await Expect(input).ToBeFocusedAsync();
        await Expect(input).ToHaveAccessibleDescriptionAsync(Copy("Add at least one tag.", "请至少添加一个标签。", chinese));

        await input.FillAsync(draft);
        await input.PressAsync("Enter");
        await Expect(tags.GetByRole(AriaRole.Listitem)).ToHaveCountAsync(1);
        await Named(demo, AriaRole.Button, "Check tags", "检查标签", chinese).PressAsync("Enter");
        await Expect(demo.GetByTestId("collection-tag-result")).ToHaveTextAsync(Copy("Checked 1 tag.", "已检查 1 个标签。", chinese));
        AssertNoUnexpectedBrowserErrors("tag editing");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CascaderRetainsValidChoicesAndRetriesTheActivePath(bool chinese)
    {
        var demo = await OpenAsync(chinese, "Delivery choices", "交付选项");
        var region = Named(demo, AriaRole.Combobox, "Region", "地区", chinese);
        var team = Named(demo, AriaRole.Combobox, "Team", "团队", chinese);
        var location = Named(demo, AriaRole.Combobox, "Location", "地点", chinese);
        var submit = Named(demo, AriaRole.Button, "Check delivery path", "检查交付路径", chinese);
        var result = demo.GetByTestId("collection-delivery-result");

        await region.SelectOptionAsync("west");
        await Expect(team).ToBeEnabledAsync();
        await region.PressAsync("Tab");
        await Expect(team).ToBeFocusedAsync();
        await team.SelectOptionAsync("studio");
        await Expect(team).ToHaveValueAsync("studio");
        await Expect(location).ToBeEnabledAsync();
        await team.PressAsync("Tab");
        await Expect(location).ToBeFocusedAsync();
        await location.SelectOptionAsync("bay");
        await Expect(location).ToHaveValueAsync("bay");
        await submit.PressAsync("Enter");
        await Expect(result).ToHaveTextAsync(Copy("Delivery path accepted.", "交付路径已接受。", chinese));

        await region.SelectOptionAsync("east");
        await Expect(team).ToHaveValueAsync("studio");
        await Expect(location).ToHaveValueAsync(string.Empty);
        await Expect(demo.GetByRole(AriaRole.Alert)).ToHaveTextAsync(
            Copy("Choose an option at every level.", "请在每一级选择一个选项。", chinese));
        await submit.PressAsync("Enter");
        await Expect(result).ToBeEmptyAsync();

        await region.SelectOptionAsync("archive");
        await Expect(team).ToBeDisabledAsync();
        await Expect(demo.GetByText(Copy("No options available.", "暂无可选项。", chinese), new() { Exact = true }).Last).ToBeVisibleAsync();
        await region.SelectOptionAsync("remote");
        await Expect(demo.GetByRole(AriaRole.Alert)).ToHaveTextAsync(Copy("Choices could not be loaded.", "无法加载选项。", chinese));
        await Named(demo, AriaRole.Button, "Retry", "重试", chinese).PressAsync("Enter");
        await Expect(region).ToBeFocusedAsync();
        await team.SelectOptionAsync("field");
        await location.SelectOptionAsync("relay");
        await submit.PressAsync("Enter");
        await Expect(result).ToHaveTextAsync(Copy("Delivery path accepted.", "交付路径已接受。", chinese));
        AssertNoUnexpectedBrowserErrors("cascading choices");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ListWindowReachesDistantRecordsAndPreservesKeyedActions(bool chinese)
    {
        var demo = await OpenAsync(chinese, "Browse files", "浏览文件");
        var viewport = Named(demo, AriaRole.Group, "Files", "文件列表", chinese);
        var list = Named(demo, AriaRole.List, "Files", "文件列表", chinese);
        var items = list.GetByRole(AriaRole.Listitem);

        await Expect(File(1)).ToBeVisibleAsync();
        Assert.InRange(await items.CountAsync(), 6, 11);
        await File(1).PressAsync("End");
        await Expect(File(180)).ToBeFocusedAsync();
        await File(180).PressAsync("PageUp");
        await Expect(File(174)).ToBeFocusedAsync();
        await File(174).PressAsync("ArrowDown");
        await Expect(File(175)).ToBeFocusedAsync();
        Assert.InRange(await items.CountAsync(), 6, 11);

        await viewport.EvaluateAsync("element => { element.scrollTop = 90 * 36; }");
        await Expect(File(93)).ToBeVisibleAsync();
        await File(93).PressAsync("Enter");
        await ExpectOpened(93, 1);
        await Named(demo, AriaRole.Button, "Refresh files", "刷新文件", chinese).PressAsync("Enter");
        await Expect(File(93)).ToContainTextAsync(Copy("Updated", "已更新", chinese));

        await Named(demo, AriaRole.Checkbox, "Render all files", "渲染所有文件", chinese).CheckAsync();
        await Expect(items).ToHaveCountAsync(180);
        await Expect(File(93)).ToHaveAttributeAsync("tabindex", "0");
        await File(93).PressAsync("Space");
        await ExpectOpened(93, 2);

        // A programmatic data refresh leaves the currently focused file as the browser's focus target.
        await Named(demo, AriaRole.Button, "Remove opened file", "移除已打开文件", chinese)
            .EvaluateAsync("button => button.click()");
        await Expect(File(93)).ToHaveCountAsync(0);
        await Expect(File(94)).ToBeFocusedAsync();
        await Named(demo, AriaRole.Textbox, "Filter files", "筛选文件", chinese).FillAsync("no-file-999");
        await Expect(items).ToHaveCountAsync(0);
        await Expect(viewport.GetByRole(AriaRole.Status)).ToHaveTextAsync(Copy("No items available.", "暂无项目。", chinese));
        AssertNoUnexpectedBrowserErrors("list activation and scrolling");

        ILocator File(int id) => Named(list, AriaRole.Button, $"File {id:000}", $"文件 {id:000}", chinese);
        async Task ExpectOpened(int id, int count) => await Expect(demo.GetByTestId("collection-list-result"))
            .ToHaveTextAsync(Copy($"Opened File {id:000} (key {id}) · {count}", $"已打开文件 {id:000}（键 {id}）· {count}", chinese));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TransferUsesOffscreenSelectionsAndAnnouncesAcceptedAndDeclinedMoves(bool chinese)
    {
        var demo = await OpenAsync(chinese, "Assign records", "分配记录");
        var source = Named(demo, AriaRole.Group, "Available records", "可用记录", chinese);
        var target = Named(demo, AriaRole.Group, "Chosen records", "已选记录", chinese);
        var forward = Named(demo, AriaRole.Button, "Move to chosen", "移至已选", chinese);
        var backward = Named(demo, AriaRole.Button, "Move to available", "移至可用", chinese);
        var filter = Named(demo, AriaRole.Textbox, "Filter records", "筛选记录", chinese);
        var hold = Named(demo, AriaRole.Checkbox, "Keep accepted assignment", "保留已接受的分配", chinese);
        var status = Named(demo, AriaRole.Group, "Transfer records", "转移记录", chinese).Locator(":scope > [role=status]");

        await Record(source, 1).PressAsync("Space");
        await Record(source, 1).PressAsync("End");
        await Expect(Record(source, 150)).ToBeFocusedAsync();
        await Record(source, 150).PressAsync("Space");
        await Record(target, 151).PressAsync("End");
        await Expect(Record(target, 300)).ToBeFocusedAsync();
        await Record(target, 300).PressAsync("Space");
        Assert.InRange(await target.GetByRole(AriaRole.Listitem).CountAsync(), 6, 11);

        await filter.FillAsync("150");
        await Named(demo, AriaRole.Button, "Refresh records", "刷新记录", chinese).PressAsync("Enter");
        await Expect(Record(source, 150)).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(source).ToHaveAccessibleDescriptionAsync(Copy("2 selected", "已选中 2 项", chinese));
        await Expect(target).ToHaveAccessibleDescriptionAsync(Copy("1 selected", "已选中 1 项", chinese));

        await hold.CheckAsync();
        await forward.PressAsync("Enter");
        await Expect(status).ToHaveTextAsync(Copy("Transfer was declined.", "转移未获接受。", chinese));
        await Expect(forward).ToBeFocusedAsync();
        await Expect(Record(source, 150)).ToHaveAttributeAsync("aria-pressed", "true");

        await hold.UncheckAsync();
        await forward.PressAsync("Space");
        await Expect(status).ToHaveTextAsync(Copy("Moved 2 items to Chosen records.", "已转移 2 项至已选记录。", chinese));
        await Expect(Record(target, 150)).ToHaveAttributeAsync("aria-pressed", "false");
        await Expect(Record(source, 150)).ToHaveCountAsync(0);
        await backward.PressAsync("Enter");
        await Expect(status).ToHaveTextAsync(Copy("Moved 1 item to Available records.", "已转移 1 项至可用记录。", chinese));
        await Expect(backward).ToBeFocusedAsync();

        await filter.FillAsync("300");
        await Expect(Record(source, 300)).ToBeVisibleAsync();
        await Expect(Record(target, 300)).ToHaveCountAsync(0);
        await filter.FillAsync("001");
        await Expect(Record(target, 1)).ToBeVisibleAsync();
        await Expect(Record(source, 1)).ToHaveCountAsync(0);
        AssertNoUnexpectedBrowserErrors("transfer");
        ILocator Record(ILocator list, int id) => Named(list, AriaRole.Button, $"Record {id:000}", $"记录 {id:000}", chinese);
    }

    private async Task<ILocator> OpenAsync(bool chinese, string englishHeading, string chineseHeading,
        [CallerMemberName] string test = "")
    {
        BeginBrowserGateTest(chinese ? "zh-Hans" : "en-US", test);
        await Page.GotoAsync(Urls.To(DemoCatalogDestinations.Forms,
            chinese ? DemoDestinationUrls.Chinese : DemoDestinationUrls.English));
        await Expect(Page.GetByText(chinese ? "交互运行时已就绪" : "Interactive runtime ready", new() { Exact = true })).ToBeVisibleAsync();
        var section = Named(Page.GetByRole(AriaRole.Main), AriaRole.Region, englishHeading, chineseHeading, chinese);
        await Expect(section).ToBeVisibleAsync();
        return section;
    }

    private static ILocator Named(ILocator within, AriaRole role, string english, string chinese, bool localized) =>
        within.GetByRole(role, new() { Name = Copy(english, chinese, localized), Exact = true });

    private static string Copy(string english, string chinese, bool localized) => localized ? chinese : english;
}
