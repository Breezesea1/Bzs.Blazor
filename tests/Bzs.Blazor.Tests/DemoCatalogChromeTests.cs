using System.Globalization;
using Bzs.Blazor.Demo.Client;

namespace Bzs.Blazor.Tests;

public sealed class DemoCatalogChromeTests
{
    [Fact]
    public void FullHostChromeHasStableDistinctDestinations()
    {
        var sections = DemoCatalogChrome.GetSections(includesServerRenderModes: true);

        Assert.Equal(7, sections.Count);
        Assert.Equal(
            ["overview", "theme-foundation", "foundation", "forms", "productivity", "feedback", "tabs", "overlays", "layout", "navigation-drawer"],
            sections[0].Destinations.Select(entry => entry.Destination.Id));
        Assert.Equal(["installation", "quick-start", "render-guide", "design-system", "upgrade"],
            sections[1].Destinations.Select(entry => entry.Destination.Id));
        Assert.Equal(["material-lab", "effects-lab"], sections[2].Destinations.Select(entry => entry.Destination.Id));
        Assert.Equal(["task-notifications", "analysis-view", "appointment", "optical-edit", "guided-workspace", "batch-details", "resource-assignment"], sections[3].Destinations.Select(entry => entry.Destination.Id));
        var icon = Assert.Single(sections[4].Destinations, entry => entry.Destination.Id == "icon");
        Assert.Equal("components/icon", icon.Destination.Route);
        Assert.Equal(["releases"], sections[5].Destinations.Select(entry => entry.Destination.Id));
        Assert.Equal(
            ["static-ssr", "interactive-server", "interactive-webassembly", "interactive-auto"],
            sections[6].Destinations.Select(entry => entry.Destination.Id));

        var destinations = sections
            .SelectMany(section => section.Destinations)
            .Select(entry => entry.Destination)
            .ToArray();
        Assert.DoesNotContain(destinations, destination => string.IsNullOrWhiteSpace(destination.Route));
        Assert.Equal(destinations.Length, destinations.Select(destination => destination.Id).Distinct().Count());
        Assert.Equal(destinations.Length, destinations.Select(destination => destination.Route).Distinct().Count());
    }

    [Fact]
    public void StandaloneHostChromeKeepsSharedDestinationsAndOnlyItsRuntime()
    {
        var sections = DemoCatalogChrome.GetSections(includesServerRenderModes: false);

        Assert.Equal(10, sections[0].Destinations.Count);
        Assert.Contains(sections[4].Destinations, entry => entry.Destination.Id == "icon");
        Assert.Equal(["releases"], sections[5].Destinations.Select(entry => entry.Destination.Id));
        Assert.Equal(
            ["interactive-webassembly"],
            sections[6].Destinations.Select(entry => entry.Destination.Id));
    }

    [Fact]
    public void RuntimeSectionFollowsHostCapabilities()
    {
        var originalUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");

            var full = DemoCatalogChrome.GetRuntimeSection(includesServerRenderModes: true);
            Assert.Equal("Render modes", full.Name);
            Assert.Equal(
                [
                    ("static-ssr", "Meaningful passive markup."),
                    ("interactive-server", "Server circuit interaction."),
                    ("interactive-webassembly", "Browser-hosted interaction."),
                    ("interactive-auto", "Automatic server-to-browser selection."),
                ],
                full.Destinations.Select(entry => (entry.Destination.Id, entry.Description)));

            var standalone = DemoCatalogChrome.GetRuntimeSection(includesServerRenderModes: false);
            Assert.Equal("Runtime", standalone.Name);
            Assert.Equal(
                [("interactive-webassembly", "Browser-hosted interaction without a server runtime.")],
                standalone.Destinations.Select(entry => (entry.Destination.Id, entry.Description)));
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }

    [Fact]
    public void ChromeNamesFollowTheActiveCultureWhileIdentityDoesNot()
    {
        var originalUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
            var english = DemoCatalogChrome.Describe(
                DemoCatalogDestinations.Forms,
                includesServerRenderModes: true);

            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-Hans");
            var chinese = DemoCatalogChrome.Describe(
                DemoCatalogDestinations.Forms,
                includesServerRenderModes: true);

            Assert.NotEqual(english.Name, chinese.Name);
            Assert.Equal("forms", english.Destination.Id);
            Assert.Equal("forms", chinese.Destination.Id);
            Assert.Equal(english.Destination.Route, chinese.Destination.Route);
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }

    [Fact]
    public void ComponentGroupsFollowHostCapabilities()
    {
        Assert.Equal(
            DemoCatalogChrome.GetComponentGroups(includesServerRenderModes: true)
                .Select(entry => entry.Destination.Id),
            DemoCatalogChrome.GetComponentGroups(includesServerRenderModes: false)
                .Select(entry => entry.Destination.Id));

        Assert.All(
            DemoCatalogDestinations.ComponentGroups,
            destination => Assert.True(
                destination.IsAvailable(DemoCatalogHostCapabilities.StandaloneRuntime
                    | DemoCatalogHostCapabilities.SharedCatalog)));
    }

    [Theory]
    [InlineData(
        "zh-Hans",
        new[] { "目录", "开始使用", "实验室", "应用示例", "组件参考", "项目", "渲染模式" },
        new[]
        {
            "概览", "主题基础", "基础组件", "表单", "生产力", "反馈", "选项卡", "浮层", "布局", "导航抽屉",
            "安装", "快速上手", "选择渲染模式", "设计系统", "从 0.7.0 升级",
            "材质实验室", "特效实验室",
            "任务与通知", "分析视图", "预约表单", "光学表格编辑", "工作区", "分组与批量修正", "资源分配",
            "全部组件", "图标",
            "版本发布",
            "静态 SSR", "交互式服务器", "交互式 WebAssembly", "交互式自动",
        })]
    [InlineData(
        "en-US",
        new[] { "Catalog", "Getting started", "Labs", "Scenarios", "Component reference", "Project", "Render modes" },
        new[]
        {
            "Overview", "Theme foundation", "Foundation components", "Forms", "Productivity", "Feedback",
            "Tabs", "Overlays", "Layout", "Navigation drawer",
            "Installation", "Quick start", "Choosing a render mode", "Design system", "Upgrade from 0.7.0",
            "Material Lab", "Effects Lab",
            "Task notifications", "Analysis view", "Appointment form", "Optical grid edit", "Guided workspace", "Groups and batch corrections", "Resource assignment",
            "All components", "Icon",
            "Releases",
            "Static SSR", "Interactive Server", "Interactive WebAssembly", "Interactive Auto",
        })]
    public void ChromeCopyMatchesTheVisitorFacingWording(
        string cultureName,
        string[] expectedSections,
        string[] expectedNames)
    {
        // Browser assertions read their expectations from this module, so wholesale copy drift is
        // only observable here.
        var originalUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
            var sections = DemoCatalogChrome.GetSections(includesServerRenderModes: true);

            Assert.Equal(expectedSections, sections.Select(section => section.Name));
            Assert.Equal(
                expectedNames,
                sections.SelectMany(section => section.Destinations).Select(entry => entry.Name));
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }

    [Fact]
    public void EveryDestinationHasChromeCopy()
    {
        DemoCatalogDestination[] destinations =
        [
            .. DemoCatalogDestinations.Catalog,
            .. DemoCatalogDestinations.Guides,
            .. DemoCatalogDestinations.Labs,
            .. DemoCatalogDestinations.Scenarios,
            DemoCatalogDestinations.Components,
            .. DemoCatalogDestinations.ComponentReferences,
            .. DemoCatalogDestinations.Project,
            .. DemoCatalogDestinations.Runtimes,
        ];

        Assert.All(
            destinations,
            destination =>
            {
                var fullEntry = DemoCatalogChrome.Describe(destination, includesServerRenderModes: true);
                Assert.False(string.IsNullOrWhiteSpace(fullEntry.Name));

                if (destination.Id is not "overview" and not "releases")
                {
                    Assert.False(string.IsNullOrWhiteSpace(fullEntry.Description));
                }
            });

        var standaloneRuntime = DemoCatalogChrome.Describe(
            DemoCatalogDestinations.InteractiveWebAssembly,
            includesServerRenderModes: false);
        var fullRuntime = DemoCatalogChrome.Describe(
            DemoCatalogDestinations.InteractiveWebAssembly,
            includesServerRenderModes: true);
        Assert.NotEqual(fullRuntime.Description, standaloneRuntime.Description);
    }
}
