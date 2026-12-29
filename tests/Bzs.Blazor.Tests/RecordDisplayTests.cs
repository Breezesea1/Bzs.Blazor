using Bunit;
using System.Globalization;

namespace Bzs.Blazor.Tests;

public sealed class RecordDisplayTests
{
    [Fact]
    public void DescriptionGroupsALabelWithItsValueAndNamesMissingValues()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        using var culture = new CultureScope("en-US");

        var record = context.Render<BzsDescriptions>(parameters => parameters
            .AddChildContent<BzsDescriptionItem>(item => item
                .Add(component => component.Label, "Reference")
                .AddChildContent("<strong>RT-204</strong>"))
            .AddChildContent<BzsDescriptionItem>(item => item
                .Add(component => component.Label, "Owner")));

        var labels = record.FindAll("dl dt");
        var values = record.FindAll("dl dd");
        Assert.Equal(["Reference", "Owner"], labels.Select(label => label.TextContent.Trim()));
        Assert.Equal(["RT-204", "Not available"], values.Select(value => value.TextContent.Trim()));
        Assert.All(labels.Zip(values), pair => Assert.Same(pair.First.ParentElement, pair.Second.ParentElement));
    }

    [Fact]
    public void StatisticPresentsItsLabelUnitAndLocalizedValueAcrossUpdates()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        using var culture = new CultureScope("en-US");

        var statistic = context.Render<BzsStatistic>(parameters => parameters
            .Add(component => component.Label, "Distance")
            .Add(component => component.Value, 1234.5m)
            .Add(component => component.Format, "N2")
            .Add(component => component.Unit, "km"));

        Assert.Equal("Distance", statistic.Find("dl dt").TextContent.Trim());
        Assert.Equal("1,234.50 km", statistic.Find("dl dd").TextContent.Trim());

        using var updatedCulture = new CultureScope("de-DE");
        statistic.Render(parameters => parameters.Add(component => component.Value, 2345.75m));
        Assert.Equal("2.345,75 km", statistic.Find("dl dd").TextContent.Trim());

        statistic.Render(parameters => parameters.Add(component => component.Value, (decimal?)null));
        Assert.Equal("Not available", statistic.Find("dl dd").TextContent.Trim());
    }

    [Fact]
    public void TimelineOrdersByInstantPreservesTiesAndLocalizesTheVisibleDates()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        using var culture = new CultureScope("en-US");
        var opened = new DateTimeOffset(2026, 3, 7, 13, 15, 0, TimeSpan.FromHours(2));
        BzsTimelineEntry[] events =
        [
            new(opened.AddHours(1).ToUniversalTime(), "Reviewed"),
            new(opened, "Opened", "Awaiting inspection"),
            new(opened, "Assigned"),
        ];
        var timeline = context.Render<BzsTimeline>(parameters => parameters.Add(component => component.Items, events));

        Assert.Collection(timeline.FindAll("ol li"),
            item => Assert.Contains("Opened", item.TextContent),
            item => Assert.Contains("Assigned", item.TextContent),
            item => Assert.Contains("Reviewed", item.TextContent));
        Assert.Equal("Reviewed", events[0].Title);
        var firstDate = timeline.Find("time");
        Assert.Equal(opened.ToString("g", CultureInfo.CurrentCulture), firstDate.TextContent.Trim());
        Assert.Equal("2026-03-07T13:15:00.0000000+02:00", firstDate.GetAttribute("datetime"));

        using var updatedCulture = new CultureScope("zh-Hans");
        timeline.Render(parameters => parameters.Add(component => component.Items,
            new[] { new BzsTimelineEntry(opened.AddDays(1), "Closed") }));
        Assert.Contains("Closed", timeline.Find("ol li").TextContent);
        Assert.DoesNotContain("Opened", timeline.Markup);
        Assert.StartsWith("2026/3/8 ", timeline.Find("time").TextContent.Trim());

        timeline.Render(parameters => parameters.Add(component => component.Items, Array.Empty<BzsTimelineEntry>()));
        Assert.DoesNotContain("Closed", timeline.Markup);
        Assert.Contains("暂无事件", timeline.Markup);
    }

    private sealed class CultureScope : IDisposable
    {
        private readonly CultureInfo _previousCulture = CultureInfo.CurrentCulture;
        private readonly CultureInfo _previousUiCulture = CultureInfo.CurrentUICulture;

        public CultureScope(string name) => CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(name);

        public void Dispose()
        {
            CultureInfo.CurrentCulture = _previousCulture;
            CultureInfo.CurrentUICulture = _previousUiCulture;
        }
    }
}
