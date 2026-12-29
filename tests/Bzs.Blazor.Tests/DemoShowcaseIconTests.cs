using System.Globalization;
using Bunit;
using Bzs.Blazor.Demo.Client;
using Bzs.Blazor.Demo.Client.Pages;
using Microsoft.Extensions.DependencyInjection;

namespace Bzs.Blazor.Tests;

public sealed class DemoShowcaseIconTests
{
    [Fact]
    public void AccessibleNameEditUpdatesTheLiveIconAndTheCurrentRazor()
    {
        using var context = CreateContext();
        using var culture = new DemoCultureScope("en-US");

        var page = context.Render<IconReference>();

        var section = page.Find("section[aria-labelledby='icon-playground-title']");
        Assert.Equal("Icon playground", section.QuerySelector("h2")?.TextContent);
        Assert.NotNull(section.QuerySelector("svg[role='img'][aria-label='Information']"));

        page.Find("input[id='icon-accessible-name']").Input("System status");

        Assert.NotNull(page.Find("svg[role='img'][aria-label='System status']"));
        Assert.Contains("AccessibleName=\"System status\"", page.Find("pre code").TextContent);
    }

    [Fact]
    public void DecorativeIconsStayOutOfTheAccessibilityTreeAndOmitTheNameFromRazor()
    {
        using var context = CreateContext();
        using var culture = new DemoCultureScope("en-US");

        var page = context.Render<IconReference>();
        page.Find("input[id='icon-accessible-name']").Input("Connection status");
        page.Find("input[type='radio'][value='decorative']").Change("decorative");

        var preview = page.Find("[aria-label='Icon preview']");
        Assert.Null(preview.QuerySelector("svg[role='img']"));
        Assert.NotNull(preview.QuerySelector("svg[aria-hidden='true']"));
        Assert.DoesNotContain("AccessibleName", page.Find("pre code").TextContent);

        page.Find("input[type='radio'][value='meaningful']").Change("meaningful");

        Assert.NotNull(page.Find("[aria-label='Icon preview'] svg[role='img'][aria-label='Connection status']"));
        Assert.Contains("AccessibleName=\"Connection status\"", page.Find("pre code").TextContent);
    }

    [Fact]
    public void RazorPreservesQuotesAmpersandsAndTransitionsInAnAccessibleName()
    {
        using var context = CreateContext();
        using var culture = new DemoCultureScope("en-US");
        var page = context.Render<IconReference>();

        page.Find("input[id='icon-accessible-name']").Input("@Support \"R&D\"");

        var icon = page.Find("[aria-label='Icon preview'] svg[role='img']");
        Assert.Equal("@Support \"R&D\"", icon.GetAttribute("aria-label"));
        Assert.Contains("AccessibleName=\"@(\"@Support \\\"R&D\\\"\")\"", page.Find("pre code").TextContent);
    }

    [Theory]
    [InlineData("zh-Hans", "图标", "参数", "键盘与无障碍", "查看源代码", "反馈")]
    [InlineData("en-US", "Icon", "Parameters", "Keyboard and accessibility", "View source", "Feedback")]
    public void TheReferenceLinksTheExampleToItsContractAndSource(
        string cultureName, string title, string parameters, string guidance, string source, string related)
    {
        using var context = CreateContext();
        using var culture = new DemoCultureScope(cultureName);
        var page = context.Render<IconReference>();

        Assert.Equal(title, page.Find("h1").TextContent.Trim());
        Assert.Contains(page.FindAll("h2, h3"), heading => heading.TextContent.Trim() == parameters);
        Assert.Contains(page.FindAll("h2, h3"), heading => heading.TextContent.Trim() == guidance);
        Assert.Contains(page.FindAll("th[scope='row']"), row => row.TextContent.Trim() == "AccessibleName");

        var links = page.FindAll("a");
        Assert.EndsWith("/src/Bzs.Blazor/Components/Icon", links.Single(link => link.TextContent.Trim() == source).GetAttribute("href"));
        Assert.Equal("feedback", links.Single(link => link.TextContent.Trim() == related).GetAttribute("href"));
    }

    private static BunitContext CreateContext()
    {
        var context = new BunitContext();
        context.Services.AddBzsBlazor();
        context.Services.AddDemoCatalog();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.JSInterop.SetupModule("./_content/Bzs.Blazor.Demo.Catalog/Components/DemoRazorSnippet.razor.js");
        return context;
    }

    private sealed class DemoCultureScope(string cultureName) : IDisposable
    {
        private readonly CultureInfo _previous = SetCulture(cultureName);

        public void Dispose() => CultureInfo.CurrentUICulture = _previous;

        private static CultureInfo SetCulture(string cultureName)
        {
            var previous = CultureInfo.CurrentUICulture;
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
            return previous;
        }
    }
}
