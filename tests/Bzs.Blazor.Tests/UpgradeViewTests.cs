using Bzs.Blazor.Consumer.Components.Pages;

namespace Bzs.Blazor.Tests;

public sealed class UpgradeViewTests
{
    [Theory]
    [InlineData(0, BzsSize.Small)]
    [InlineData(1, BzsSize.Medium)]
    [InlineData(2, BzsSize.Large)]
    public void OldSizeOrdinalsDoNotDriftWhenNewSizesAreInserted(int ordinal, BzsSize expected)
    {
        Assert.Equal(expected, UpgradeView.Size(ordinal));
        Assert.Throws<FormatException>(() => UpgradeView.Size(ordinal + 3));
    }

    [Fact]
    public void RenamesKnownKeysAndLeavesNewColumnsAtTheirDefaults()
    {
        var result = UpgradeView.ConvertColumns(UpgradeView.Original);
        Assert.Equal(["lead", "name"], result.ColumnOrder);
        Assert.Collection(result.Columns,
            lead => { Assert.Equal("lead", lead.ColumnKey); Assert.Equal(160d, lead.Width); Assert.Null(lead.Visible); },
            name => { Assert.Equal("name", name.ColumnKey); Assert.Equal(210d, name.Width); });
    }

    [Theory]
    [InlineData("{")]
    [InlineData("""{"columns":[]}""")]
    [InlineData("""{"version":"1.0.0","columns":[]}""")]
    [InlineData("""{"version":"0.7.0","columns":[{"key":"name","hidden":"false"}]}""")]
    [InlineData("""{"version":"0.7.0","columns":[{"key":"lead"},{"key":"owner"}]}""")]
    [InlineData("""{"version":"0.7.0","columns":[{"key":"name","width":47}]}""")]
    [InlineData("""{"version":"0.7.0","columns":[{"key":"region","width":1601}]}""")]
    [InlineData("""{"version":"0.7.0","columns":[{"key":"lead","hidden":true},{"key":"region","hidden":true},{"key":"name","hidden":true}]}""")]
    [InlineData("""{"version":"0.7.0","columns":[{"key":null}]}""")]
    [InlineData("""{"version":"0.7.0","columns":[{"key":" "}]}""")]
    public void InvalidSavedLayoutsRequireExplicitRecovery(string json) =>
        Assert.Throws<FormatException>(() => UpgradeView.ConvertColumns(json));
}
