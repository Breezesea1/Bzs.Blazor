using Bzs.Blazor.Site.Client;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using Microsoft.Playwright.Xunit;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class ProductivityDemoTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task StaticSsrReturnsPassiveProductivityMarkupWithoutLoadingTheProvider()
    {
        BeginBrowserGateTest("static");
        using var client = new HttpClient();
        var response = await client.GetAsync(server.Urls.ProductivityRenderMode("static", DemoDestinationUrls.English));
        var html = await response.Content.ReadAsStringAsync();

        response.EnsureSuccessStatusCode();
        Assert.Contains("data-testid=\"productivity-workbench\"", html, StringComparison.Ordinal);
        Assert.Contains("data-bzs-interactive=\"false\"", html, StringComparison.Ordinal);
        Assert.Contains("Focus me", html, StringComparison.Ordinal);
        Assert.Contains("aria-label=\"Open review details\"", html, StringComparison.Ordinal);
        Assert.Contains("<nav", html, StringComparison.Ordinal);
        Assert.Contains("role=\"combobox\"", html, StringComparison.Ordinal);
        Assert.Contains("type=\"file\"", html, StringComparison.Ordinal);
        Assert.Contains("aria-busy=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("Loading data", html, StringComparison.Ordinal);
        Assert.Contains("Review queue", html, StringComparison.Ordinal);
        Assert.DoesNotContain("role=\"tooltip\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CompactGridRowsUseTheSelectedCatalogLanguage()
    {
        BeginBrowserGateTest("static-zh-Hans");
        using var client = new HttpClient();
        var response = await client.GetAsync(
            server.Urls.ProductivityRenderMode("static", DemoDestinationUrls.Chinese));
        var html = System.Net.WebUtility.HtmlDecode(
            await response.Content.ReadAsStringAsync());

        response.EnsureSuccessStatusCode();
        Assert.Contains("发布说明", html, StringComparison.Ordinal);
        Assert.Contains("键盘审计", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Release notes", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Keyboard audit", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task NamedAvatarShowsACompactTruncatableIdentity()
    {
        BeginBrowserGateTest("named-avatar");
        await Page.SetViewportSizeAsync(360, 800);
        var response = await Page.GotoAsync(
            server.Urls.ProductivityRenderMode("auto", DemoDestinationUrls.English));
        Assert.True(response?.Ok ?? false);
        await Expect(Page.GetByTestId("productivity-workbench"))
            .ToHaveAttributeAsync("data-bzs-interactive", "true");

        var statusRow = Page.Locator("[aria-label='Status primitives']:visible");
        ILocator? name = null;
        foreach (var candidate in await statusRow.Locator("span").AllAsync())
        {
            if (string.Equals(
                    (await candidate.TextContentAsync())?.Trim(),
                    "Alicia Santos",
                    StringComparison.Ordinal)
                && await candidate.IsVisibleAsync())
            {
                name = candidate;
                break;
            }
        }

        Assert.NotNull(name);
        await Expect(name).ToBeVisibleAsync();
        await Expect(name).ToHaveCSSAsync("white-space", "nowrap");
        await Expect(name).ToHaveCSSAsync("text-overflow", "ellipsis");

        var identity = name.Locator("..");
        await identity.EvaluateAsync(
            "element => element.style.setProperty('max-inline-size', '6rem')");
        var overflowMetrics = await name.EvaluateAsync<int[]>(
            "element => [element.scrollWidth, element.clientWidth]");
        var identityMetrics = await identity.EvaluateAsync<int[]>(
            "element => [element.scrollWidth, element.clientWidth, parseInt(getComputedStyle(element).maxInlineSize)]");
        Assert.True(
            overflowMetrics[0] > overflowMetrics[1],
            $"Expected the name to overflow, but its scroll/client widths were {overflowMetrics[0]}/{overflowMetrics[1]}px "
            + $"and the identity scroll/client/max widths were {identityMetrics[0]}/{identityMetrics[1]}/{identityMetrics[2]}px.");

        await identity.EvaluateAsync(
            "element => {"
            + " element.style.setProperty('--bzs-radius-control', '3px');"
            + " element.style.setProperty('--bzs-radius-container', '13px');"
            + " }");
        var visual = identity.Locator("[data-bzs-avatar-visual]");
        await Expect(visual).ToHaveCSSAsync("border-top-left-radius", "13px");
        await Expect(identity).ToHaveCSSAsync("border-top-width", "0px");
        await Expect(visual).ToHaveCSSAsync("border-top-width", "0px");
        var visualShadow = await visual.EvaluateAsync<string>(
            "element => getComputedStyle(element).boxShadow");
        Assert.NotEqual("none", visualShadow);
        Assert.DoesNotContain("inset", visualShadow, StringComparison.OrdinalIgnoreCase);

        var identityBox = await identity.BoundingBoxAsync();
        var statusRowBox = await statusRow.BoundingBoxAsync();
        Assert.NotNull(identityBox);
        Assert.NotNull(statusRowBox);
        Assert.True(identityBox.Width <= statusRowBox.Width + 0.5f);

        await Page.SetViewportSizeAsync(320, 800);
        await identity.EvaluateAsync(
            "element => element.style.setProperty('max-inline-size', '7rem')");
        await Expect(name).ToHaveCSSAsync("white-space", "normal");
        Assert.False(await name.EvaluateAsync<bool>(
            "element => element.scrollWidth > element.clientWidth"));
        AssertNoUnexpectedBrowserErrors("Named avatar");
    }

    [Theory]
    [InlineData("server")]
    [InlineData("webassembly")]
    [InlineData("auto")]
    public async Task InteractiveRenderModesExerciseTheNewComponentWorkflow(string renderMode)
    {
        BeginBrowserGateTest(renderMode);
        await Page.SetViewportSizeAsync(1280, 900);
        var response = await Page.GotoAsync(server.Urls.ProductivityRenderMode(renderMode, DemoDestinationUrls.English));
        Assert.True(response?.Ok ?? false);

        await Expect(Page.GetByTestId("productivity-workbench"))
            .ToHaveAttributeAsync("data-bzs-interactive", "true");
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Operational workbench" }))
            .ToBeVisibleAsync();
        await Expect(Page.GetByRole(AriaRole.Navigation, new() { Name = "Productivity breadcrumb" }))
            .ToBeVisibleAsync();
        var workbenchNavigation = Page.GetByRole(
            AriaRole.Navigation,
            new() { Name = "Workbench navigation" });
        await Expect(workbenchNavigation).ToBeVisibleAsync();
        await Expect(Page.Locator("[aria-label='Status primitives']")
            .GetByText("Alicia Santos", new() { Exact = true }))
            .ToBeVisibleAsync();
        await Expect(Page.GetByText("7", new() { Exact = true })).ToBeVisibleAsync();

        var reviewQueueDisclosure = workbenchNavigation.GetByText("Review queue", new() { Exact = true });
        var assignedLink = workbenchNavigation.GetByRole(
            AriaRole.Link,
            new() { Name = "Assigned", Exact = true });
        await Expect(assignedLink).ToBeVisibleAsync();
        await reviewQueueDisclosure.ClickAsync();
        await Expect(assignedLink).ToBeHiddenAsync();

        var reviewFilter = Page.GetByRole(
            AriaRole.Button,
            new() { Name = "Needs review", Exact = true });
        var selectedReviewFilterBox = await reviewFilter.BoundingBoxAsync();
        Assert.NotNull(selectedReviewFilterBox);
        await reviewFilter.ClickAsync();
        await Expect(reviewFilter).ToHaveAttributeAsync("aria-pressed", "false");
        var unselectedReviewFilterBox = await reviewFilter.BoundingBoxAsync();
        Assert.NotNull(unselectedReviewFilterBox);
        Assert.InRange(
            Math.Abs(selectedReviewFilterBox.Width - unselectedReviewFilterBox.Width),
            0,
            0.5f);

        var removeReviewFilter = Page.GetByRole(
            AriaRole.Button,
            new() { Name = "Remove review filter", Exact = true });
        await removeReviewFilter.ClickAsync();
        await Expect(removeReviewFilter).ToHaveCountAsync(0);
        await Expect(Page.GetByText("Needs review", new() { Exact = true })).ToHaveCountAsync(0);

        var reviewGrid = Page.GetByRole(AriaRole.Table, new() { Name = "Review queue" });
        await Expect(reviewGrid).ToBeVisibleAsync();
        await Expect(reviewGrid.GetByRole(AriaRole.Row)).ToHaveCountAsync(6);
        await Expect(Page.GetByTestId("productivity-grid-refresh-status"))
            .ToHaveTextAsync("The DataGrid is ready to refresh.");
        await Page.GetByRole(
            AriaRole.Button,
            new() { Name = "Refresh the current DataGrid request", Exact = true }).ClickAsync();
        await Expect(Page.GetByTestId("productivity-grid-refresh-status"))
            .ToHaveTextAsync("The DataGrid refreshed with the same provider request.");
        await Expect(reviewGrid.GetByRole(AriaRole.Button, new() { Name = "Rows per page", Exact = true }))
            .ToHaveCountAsync(0);
        var pageSizeOnlyGrid = Page.GetByTestId("productivity-page-size-only-grid");
        await Expect(pageSizeOnlyGrid).ToBeVisibleAsync();
        var pageSizeOnlyTable = pageSizeOnlyGrid.GetByRole(
            AriaRole.Table,
            new() { Name = "Page-size selector only", Exact = true });
        await Expect(pageSizeOnlyTable).ToBeVisibleAsync();
        await Expect(pageSizeOnlyGrid).ToHaveAttributeAsync(
            "data-testid",
            "productivity-page-size-only-grid");
        var pageSizeOnlySelector = pageSizeOnlyGrid.GetByRole(
            AriaRole.Button,
            new() { Name = "Rows per page", Exact = true });
        await Expect(pageSizeOnlySelector).ToBeVisibleAsync();
        await Expect(pageSizeOnlyGrid.GetByRole(AriaRole.Navigation, new() { Name = "Data pagination", Exact = true }))
            .ToHaveCountAsync(0);
        await Expect(pageSizeOnlyTable.GetByRole(AriaRole.Row)).ToHaveCountAsync(2);
        await pageSizeOnlySelector.ClickAsync();
        await pageSizeOnlyGrid.GetByRole(
            AriaRole.Option,
            new() { Name = "2", Exact = true }).ClickAsync();
        await Expect(pageSizeOnlyTable.GetByRole(AriaRole.Row)).ToHaveCountAsync(3);
        var selectAllRows = reviewGrid.GetByRole(
            AriaRole.Checkbox,
            new() { Name = "Select all rows on this page", Exact = true });
        await Expect(selectAllRows).Not.ToBeCheckedAsync();
        await reviewGrid.GetByRole(
            AriaRole.Checkbox,
            new() { Name = "Select row 1", Exact = true }).ClickAsync();
        await Expect(selectAllRows).ToHaveAttributeAsync("aria-checked", "mixed");
        await Expect(selectAllRows).ToHaveJSPropertyAsync("indeterminate", true);
        await selectAllRows.FocusAsync();
        await selectAllRows.PressAsync("Space");
        await Expect(selectAllRows).ToBeCheckedAsync();

        var tooltipTrigger = Page.GetByRole(AriaRole.Button, new() { Name = "Focus me" });
        await tooltipTrigger.FocusAsync();
        await Expect(Page.GetByRole(AriaRole.Tooltip)).ToContainTextAsync("keyboard and pointer");

        await Page.GetByRole(AriaRole.Button, new() { Name = "Open review details" }).ClickAsync();
        await Expect(Page.GetByRole(AriaRole.Dialog, new() { Name = "Review details" }))
            .ToContainTextAsync("Two reviewers");
        await Page.Keyboard.PressAsync("Escape");

        await Page.GetByRole(AriaRole.Button, new() { Name = "Open review actions" }).ClickAsync();
        await Page.GetByRole(AriaRole.Menuitem, new() { Name = "Mark ready" }).ClickAsync();
        await Expect(Page.GetByText("Review marked ready.", new() { Exact = true })).ToBeVisibleAsync();

        await Page.GetByText("Right-click this review", new() { Exact = true })
            .ClickAsync(new() { Button = MouseButton.Right });
        await Page.GetByRole(AriaRole.Menuitem, new() { Name = "Copy link" }).ClickAsync();
        await Expect(Page.GetByText("Review link copied.", new() { Exact = true })).ToBeVisibleAsync();

        var owner = Page.GetByRole(AriaRole.Combobox, new() { Name = "Review owner" });
        await owner.FillAsync("Alicia");
        await Expect(Page.GetByRole(AriaRole.Option, new() { Name = "Alicia Santos" }))
            .ToBeVisibleAsync();
        await Page.GetByRole(AriaRole.Option, new() { Name = "Alicia Santos" }).ClickAsync();
        await Expect(owner).ToHaveValueAsync("Alicia Santos");

        await Page.GetByTestId("productivity-upload").SetInputFilesAsync(new FilePayload
        {
            Name = "review.pdf",
            MimeType = "application/pdf",
            Buffer = "Productivity upload"u8.ToArray(),
        });
        await Expect(Page.GetByText("review.pdf", new() { Exact = true })).ToBeVisibleAsync();

        await reviewGrid.GetByRole(AriaRole.Button, new() { Name = "Review", Exact = true }).ClickAsync();
        await Expect(reviewGrid.GetByRole(
                AriaRole.Columnheader,
                new() { NameRegex = new Regex("^Review\\b") }))
            .ToHaveAttributeAsync("aria-sort", "ascending");
        await Page.GetByTestId("productivity-grid")
            .GetByRole(AriaRole.Button, new() { Name = "Go to next page" })
            .ClickAsync();
        await Expect(Page).ToHaveURLAsync(new Regex($"/productivity/{renderMode}(?:\\?|$)"));
        await Expect(reviewGrid.GetByRole(AriaRole.Row)).ToHaveCountAsync(4);
        await Expect(selectAllRows).Not.ToBeCheckedAsync();
        AssertNoUnexpectedBrowserErrors($"productivity {renderMode} workflow");
    }

    [Theory]
    [InlineData("server")]
    [InlineData("webassembly")]
    [InlineData("auto")]
    public async Task ControlledSelectAllRestoresStateWhenTheParentRejectsTheChange(string renderMode)
    {
        BeginBrowserGateTest(renderMode);
        var response = await Page.GotoAsync(
            server.Urls.ProductivityRenderMode(renderMode, DemoDestinationUrls.English)
            + "&rejectGridSelection=true");
        Assert.True(response?.Ok ?? false);

        await Expect(Page.GetByTestId("productivity-workbench"))
            .ToHaveAttributeAsync("data-bzs-interactive", "true");
        var selectAllRows = Page.GetByRole(
            AriaRole.Table,
            new() { Name = "Review queue" }).GetByRole(
                AriaRole.Checkbox,
                new() { Name = "Select all rows on this page", Exact = true });

        await selectAllRows.ClickAsync();

        await Expect(selectAllRows).Not.ToBeCheckedAsync();
        await Expect(selectAllRows).ToHaveJSPropertyAsync("indeterminate", false);

        var row = Page.GetByRole(AriaRole.Checkbox, new() { Name = "Select row 1", Exact = true });
        await row.PressAsync("Space");
        await Expect(row).Not.ToBeCheckedAsync();
        await row.ClickAsync();
        await Expect(row).Not.ToBeCheckedAsync();
    }

    [Theory]
    [InlineData("server")]
    [InlineData("webassembly")]
    [InlineData("auto")]
    public async Task ControlledSingleSelectionWorksThroughPointerAndKeyboard(string renderMode)
    {
        BeginBrowserGateTest($"single-grid-selection-{renderMode}");
        var response = await Page.GotoAsync(server.Urls.ProductivityRenderMode(renderMode, DemoDestinationUrls.English)
            + "&singleGridSelection=true");
        Assert.True(response?.Ok ?? false);
        await Expect(Page.GetByTestId("productivity-workbench")).ToHaveAttributeAsync("data-bzs-interactive", "true");

        var table = Page.GetByRole(AriaRole.Table, new() { Name = "Review queue", Exact = true });
        var first = Page.GetByRole(AriaRole.Radio, new() { Name = "Select row 1", Exact = true });
        var second = Page.GetByRole(AriaRole.Radio, new() { Name = "Select row 2", Exact = true });
        var selectedRow = table.Locator("[data-bzs-data-grid-selected='true']");
        await first.ClickAsync();
        await Expect(selectedRow.Filter(new() { Has = first })).ToBeVisibleAsync();
        await Expect(first).ToBeCheckedAsync();
        await first.PressAsync("ArrowDown");
        await Expect(selectedRow.Filter(new() { Has = second })).ToBeVisibleAsync();
        await Expect(second).ToBeCheckedAsync();
        await Expect(first).Not.ToBeCheckedAsync();
        AssertNoUnexpectedBrowserErrors("single DataGrid selection");
    }

    [Theory]
    [InlineData("server")]
    [InlineData("webassembly")]
    [InlineData("auto")]
    public async Task ColumnFilterPanelUpdatesRowsAndExposesClearableSummary(string renderMode)
    {
        BeginBrowserGateTest($"filter-{renderMode}");
        var response = await Page.GotoAsync(
            server.Urls.ProductivityRenderMode(renderMode, DemoDestinationUrls.English));
        Assert.True(response?.Ok ?? false);
        await Expect(Page.GetByTestId("productivity-workbench"))
            .ToHaveAttributeAsync("data-bzs-interactive", "true");

        var gridRoot = Page.GetByTestId("productivity-grid");
        var reviewGrid = gridRoot.GetByRole(AriaRole.Table, new() { Name = "Review queue" });
        await reviewGrid.GetByRole(
            AriaRole.Button,
            new() { Name = "Owner column menu", Exact = true }).ClickAsync();
        var operatorOptions = reviewGrid.GetByRole(AriaRole.Radio);
        await Expect(operatorOptions).ToHaveCountAsync(7);
        await operatorOptions.GetByText("Starts with", new() { Exact = true }).ClickAsync();
        var ownerFilter = reviewGrid.GetByRole(
            AriaRole.Textbox,
            new() { Name = "Owner filter value", Exact = true });
        await ownerFilter.FillAsync("Alicia");
        await reviewGrid.GetByRole(
            AriaRole.Button,
            new() { Name = "Apply Owner filter", Exact = true }).ClickAsync();

        await Expect(reviewGrid.GetByRole(AriaRole.Row)).ToHaveCountAsync(4);
        await Expect(gridRoot.GetByText("Active filters: 1", new() { Exact = true }))
            .ToBeVisibleAsync();
        var clearFilter = gridRoot.GetByRole(
            AriaRole.Button,
            new() { Name = "Clear Owner filter", Exact = true });
        await Expect(clearFilter).ToBeVisibleAsync();
        await clearFilter.ClickAsync();
        await Expect(reviewGrid.GetByRole(AriaRole.Row)).ToHaveCountAsync(6);
        await Expect(gridRoot.GetByText("Active filters: 1", new() { Exact = true }))
            .ToHaveCountAsync(0);
        AssertNoUnexpectedBrowserErrors($"DataGrid filter workflow {renderMode}");
    }

    [Fact]
    public async Task ColumnFilterPanelRemainsReachableBesideTheNavigationDrawer()
    {
        BeginBrowserGateTest("column-menu-drawer");
        await Page.SetViewportSizeAsync(800, 1000);
        var response = await Page.GotoAsync(
            server.Urls.ProductivityRenderMode("server", DemoDestinationUrls.English));
        Assert.True(response?.Ok ?? false);
        await Expect(Page.GetByTestId("productivity-workbench"))
            .ToHaveAttributeAsync("data-bzs-interactive", "true");

        var grid = Page.GetByTestId("productivity-workbench-grid");
        await grid.GetByRole(
            AriaRole.Button,
            new() { Name = "Review column menu", Exact = true }).ClickAsync();
        var filterValue = grid.GetByRole(
            AriaRole.Textbox,
            new() { Name = "Review filter value", Exact = true });
        await Expect(filterValue).ToBeVisibleAsync();
        var unobscured = await filterValue.EvaluateAsync<bool>(
            """
            element => {
                const rect = element.getBoundingClientRect();
                return [0.1, 0.5, 0.9].every(fraction => {
                    const top = document.elementFromPoint(
                        rect.left + rect.width * fraction, rect.top + rect.height / 2);
                    return top === element || element.contains(top);
                });
            }
            """);
        await Page.ScreenshotAsync(new()
        {
            Path = Path.Combine(RepositoryLayout.Root, "TestResults", "column-filter-drawer.png"),
        });
        Assert.True(unobscured, "The column filter input is obscured by the navigation drawer or clipped.");
        await filterValue.FillAsync("Warehouse");
        await grid.GetByRole(
            AriaRole.Button,
            new() { Name = "Apply Review filter", Exact = true }).ClickAsync();
        await Expect(grid.GetByText("Showing 1-1 of 1", new() { Exact = true })).ToBeVisibleAsync();
        AssertNoUnexpectedBrowserErrors("Column filter beside navigation drawer");
    }

    [Fact]
    public async Task MenuKeyboardNavigationDoesNotScrollTheDocument()
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(800, 420);
        await Page.GotoAsync(server.Urls.ProductivityRenderMode("server", DemoDestinationUrls.English));
        await Expect(Page.GetByTestId("productivity-workbench"))
            .ToHaveAttributeAsync("data-bzs-interactive", "true");

        var trigger = Page.GetByRole(AriaRole.Button, new() { Name = "Open review actions" });
        await trigger.ScrollIntoViewIfNeededAsync();
        await trigger.FocusAsync();
        var scrollRegion = Page.Locator("#main-content");
        var initialScrollTop = await scrollRegion.EvaluateAsync<double>("element => element.scrollTop");
        Assert.True(initialScrollTop > 0);

        await trigger.PressAsync("ArrowDown");
        var firstItem = Page.GetByRole(AriaRole.Menuitem, new() { Name = "Mark ready" });
        var lastItem = Page.GetByRole(AriaRole.Menuitem, new() { Name = "Assign reviewer" });
        await Expect(firstItem).ToBeFocusedAsync();
        await AssertScrollPositionAsync(scrollRegion, initialScrollTop);

        await firstItem.PressAsync("End");
        await Expect(lastItem).ToBeFocusedAsync();
        await AssertScrollPositionAsync(scrollRegion, initialScrollTop);

        await lastItem.PressAsync("Home");
        await Expect(firstItem).ToBeFocusedAsync();
        await AssertScrollPositionAsync(scrollRegion, initialScrollTop);

        await firstItem.PressAsync("ArrowDown");
        await Expect(lastItem).ToBeFocusedAsync();
        await AssertScrollPositionAsync(scrollRegion, initialScrollTop);
        AssertNoUnexpectedBrowserErrors("menu keyboard scroll suppression");
    }

    [Theory]
    [InlineData("server")]
    [InlineData("webassembly")]
    [InlineData("auto")]
    public async Task WorkbenchGridSearchesSortsHidesColumnsAndSummarizesEveryQueriedRow(string renderMode)
    {
        BeginBrowserGateTest($"workbench-grid-{renderMode}");
        var response = await Page.GotoAsync(
            server.Urls.ProductivityRenderMode(renderMode, DemoDestinationUrls.English));
        Assert.True(response?.Ok ?? false);
        await Expect(Page.GetByTestId("productivity-workbench"))
            .ToHaveAttributeAsync("data-bzs-interactive", "true");

        var gridRoot = Page.GetByTestId("productivity-workbench-grid");
        var grid = gridRoot.GetByRole(AriaRole.Table, new() { Name = "Review portfolio" });
        await Expect(grid).ToBeVisibleAsync();

        // Footer aggregates summarize every queried row, not only the rendered page.
        var footer = gridRoot.Locator("tfoot");
        await Expect(footer).ToContainTextAsync("6");
        await Expect(footer).ToContainTextAsync("55.0");
        await Expect(gridRoot.GetByText("Showing 1-4 of 6", new() { Exact = true })).ToBeVisibleAsync();

        // Global search narrows rows and the aggregates follow it.
        var search = gridRoot.GetByRole(AriaRole.Searchbox, new() { Name = "Search reviews" });
        await search.FillAsync("Warehouse");
        await Expect(gridRoot.GetByText("Showing 1-1 of 1", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(footer).ToContainTextAsync("8");
        await gridRoot.GetByRole(AriaRole.Button, new() { Name = "Clear search", Exact = true })
            .ClickAsync();
        await Expect(gridRoot.GetByText("Showing 1-4 of 6", new() { Exact = true })).ToBeVisibleAsync();

        // Multi-sort accumulates precedence across two columns.
        await grid.GetByRole(AriaRole.Columnheader, new() { NameRegex = new Regex("^Owner\\b") })
            .GetByRole(AriaRole.Button, new() { Name = "Owner", Exact = true })
            .ClickAsync();
        await grid.GetByRole(AriaRole.Button, new() { Name = "Hours column menu", Exact = true })
            .ClickAsync();
        await grid.GetByRole(AriaRole.Button, new() { Name = "Add to sort", Exact = true }).ClickAsync();
        await Expect(gridRoot.Locator("[data-bzs-data-grid-sort-precedence]")).ToHaveCountAsync(2);

        // Row details expand through the controlled expansion keys.
        await gridRoot.GetByRole(AriaRole.Button, new() { Name = "Expand row 1", Exact = true })
            .ClickAsync();
        await Expect(gridRoot.Locator("[data-bzs-data-grid-detail-panel]")).ToHaveCountAsync(1);
        await Expect(gridRoot.GetByText("Current status", new() { Exact = true })).ToBeVisibleAsync();

        // The column chooser removes a column from the rendered table.
        await gridRoot.GetByRole(AriaRole.Button, new() { Name = "Choose visible columns", Exact = true })
            .ClickAsync();
        await gridRoot.Locator("[data-bzs-data-grid-chooser-option='status']")
            .GetByRole(AriaRole.Checkbox)
            .ClickAsync();
        await Expect(grid.GetByRole(AriaRole.Columnheader, new() { NameRegex = new Regex("^Status\\b") }))
            .ToHaveCountAsync(0);

        AssertNoUnexpectedBrowserErrors($"workbench DataGrid {renderMode}");
    }

    [Theory]
    [InlineData("server")]
    [InlineData("auto")]
    public async Task WorkbenchGridColumnsResizeThroughTheKeyboard(string renderMode)
    {
        BeginBrowserGateTest($"workbench-resize-{renderMode}");
        var response = await Page.GotoAsync(
            server.Urls.ProductivityRenderMode(renderMode, DemoDestinationUrls.English));
        Assert.True(response?.Ok ?? false);
        await Expect(Page.GetByTestId("productivity-workbench"))
            .ToHaveAttributeAsync("data-bzs-interactive", "true");

        var gridRoot = Page.GetByTestId("productivity-workbench-grid");
        var handle = gridRoot.Locator("[data-bzs-data-grid-resize='owner']");
        await Expect(handle).ToHaveAttributeAsync("aria-label", "Resize Owner column");
        await Expect(handle).ToHaveAttributeAsync("aria-valuenow", new Regex(@"^\d+$"));

        var header = gridRoot.Locator("thead th[data-bzs-data-grid-column='owner']");
        var before = await MeasureWidthAsync(header);
        await handle.PressAsync("ArrowRight");
        await Expect(header).ToHaveAttributeAsync("data-bzs-width", new Regex(@"^\d+px$"));
        await Expect(gridRoot.Locator("colgroup col[data-bzs-data-grid-column='owner']"))
            .ToHaveAttributeAsync("style", new Regex(@"width: \d+px"));
        Assert.True(await MeasureWidthAsync(header) > before);

        AssertNoUnexpectedBrowserErrors($"workbench DataGrid resize {renderMode}");
    }

    [Fact]
    public async Task WorkbenchGridFreezesAdjacentColumnsAndKeepsCellsAlignedDuringHorizontalScroll()
    {
        BeginBrowserGateTest("workbench-freeze");
        await Page.SetViewportSizeAsync(590, 900);
        var response = await Page.GotoAsync(server.Urls.ProductivityRenderMode("server", DemoDestinationUrls.English));
        Assert.True(response?.Ok ?? false);
        await Expect(Page.GetByTestId("productivity-workbench")).ToHaveAttributeAsync("data-bzs-interactive", "true");

        var grid = Page.GetByTestId("productivity-workbench-grid");
        await grid.GetByRole(AriaRole.Button, new() { Name = "Owner column menu", Exact = true }).ClickAsync();
        await grid.GetByRole(AriaRole.Button, new() { Name = "Freeze at start", Exact = true }).ClickAsync();
        var header = grid.Locator("thead th[data-bzs-data-grid-column='owner']");
        await Expect(header).ToHaveAttributeAsync("data-bzs-sticky", "start");

        var viewport = grid.Locator(".bzs-data-grid__viewport");
        Assert.True(await viewport.EvaluateAsync<bool>("element => element.scrollWidth > element.clientWidth"));
        await viewport.EvaluateAsync("element => { element.scrollLeft = element.scrollWidth; }");
        var title = grid.Locator("thead th[data-bzs-data-grid-column='title']");
        var cell = grid.Locator("tbody tr").First.Locator("td[data-bzs-data-grid-column='owner']");
        var titleBounds = (await title.BoundingBoxAsync())!;
        var headerBounds = (await header.BoundingBoxAsync())!;
        var cellBounds = (await cell.BoundingBoxAsync())!;
        Assert.InRange(Math.Abs(headerBounds.X - cellBounds.X), 0, 1);
        Assert.InRange(Math.Abs(titleBounds.X + titleBounds.Width - headerBounds.X), 0, 1);
        AssertNoUnexpectedBrowserErrors("workbench DataGrid freeze");
    }

    [Fact]
    public async Task RejectedGridLayoutKeepsNativeWidthAndVisibility()
    {
        BeginBrowserGateTest("workbench-reject-layout");
        var response = await Page.GotoAsync(server.Urls.ProductivityRenderMode("server", DemoDestinationUrls.English)
            + "&rejectGridLayout=true");
        Assert.True(response?.Ok ?? false);
        await Expect(Page.GetByTestId("productivity-workbench")).ToHaveAttributeAsync("data-bzs-interactive", "true");

        var grid = Page.GetByTestId("productivity-workbench-grid");
        var handle = grid.GetByRole(AriaRole.Separator, new() { Name = "Resize Owner column", Exact = true });
        await Expect(handle).ToHaveAttributeAsync("aria-valuenow", new Regex(@"^\d+$"));
        var header = grid.Locator("thead th[data-bzs-data-grid-column='owner']");
        var width = await MeasureWidthAsync(header);
        await handle.PressAsync("ArrowRight");
        await Expect(header).ToHaveAttributeAsync("data-bzs-width", "10rem");
        Assert.InRange(Math.Abs(await MeasureWidthAsync(header) - width), 0, 1);

        await grid.GetByRole(AriaRole.Button, new() { Name = "Choose visible columns", Exact = true }).ClickAsync();
        var owner = grid.GetByRole(AriaRole.Checkbox, new() { Name = "Owner", Exact = true });
        await owner.ClickAsync();
        await Expect(owner).ToBeCheckedAsync();
        await Expect(header).ToBeVisibleAsync();
        AssertNoUnexpectedBrowserErrors("workbench DataGrid rejected layout");
    }

    [Fact]
    public async Task WorkbenchGridCommitsThePointerDragWidth()
    {
        BeginBrowserGateTest("workbench-pointer-resize");
        var response = await Page.GotoAsync(server.Urls.ProductivityRenderMode("server", DemoDestinationUrls.English));
        Assert.True(response?.Ok ?? false);
        await Expect(Page.GetByTestId("productivity-workbench")).ToHaveAttributeAsync("data-bzs-interactive", "true");

        var grid = Page.GetByTestId("productivity-workbench-grid");
        var handle = grid.GetByRole(AriaRole.Separator, new() { Name = "Resize Owner column", Exact = true });
        await Expect(handle).ToHaveAttributeAsync("aria-valuenow", new Regex(@"^\d+$"));
        await handle.ScrollIntoViewIfNeededAsync();
        var bounds = (await handle.BoundingBoxAsync())!;
        var header = grid.Locator("thead th[data-bzs-data-grid-column='owner']");
        var width = await MeasureWidthAsync(header);
        var x = bounds.X + bounds.Width / 2;
        var y = bounds.Y + bounds.Height / 2;
        await Page.Mouse.MoveAsync(x, y);
        await Page.Mouse.DownAsync();
        await Page.Mouse.MoveAsync(x + 32, y, new() { Steps = 4 });
        await Page.Mouse.UpAsync();

        await Expect(header).ToHaveAttributeAsync("data-bzs-width", $"{Math.Round(width + 32)}px");
        Assert.True(await MeasureWidthAsync(header) > width);
        AssertNoUnexpectedBrowserErrors("workbench DataGrid pointer resize");
    }

    private static async Task<double> MeasureWidthAsync(ILocator locator) =>
        await locator.EvaluateAsync<double>("element => element.getBoundingClientRect().width");

    private static async Task AssertScrollPositionAsync(
        ILocator scrollRegion,
        double expectedScrollTop)
    {
        var actualScrollTop = await scrollRegion.EvaluateAsync<double>("element => element.scrollTop");
        Assert.Equal(expectedScrollTop, actualScrollTop);
    }
}
