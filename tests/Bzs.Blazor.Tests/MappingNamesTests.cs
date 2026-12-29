namespace Bzs.Blazor.Tests;

public sealed class MappingNamesTests
{
    public static TheoryData<BzsSeverity, string, BzsIconData> SeverityMappings => new()
    {
        { BzsSeverity.Information, "information", BzsIcons.Info },
        { BzsSeverity.Success, "success", BzsIcons.Success },
        { BzsSeverity.Warning, "warning", BzsIcons.Warning },
        { BzsSeverity.Error, "error", BzsIcons.Error },
    };

    [Theory]
    [MemberData(nameof(SeverityMappings))]
    public void SeverityMapsToItsNameAndIcon(
        BzsSeverity severity,
        string expectedName,
        BzsIconData expectedIcon)
    {
        Assert.Equal(expectedName, BzsSeverityNames.Name(severity));
        Assert.Same(expectedIcon, BzsSeverityNames.Icon(severity));
    }

    [Theory]
    [InlineData(BzsSeverity.Information, false)]
    [InlineData(BzsSeverity.Success, false)]
    [InlineData(BzsSeverity.Warning, false)]
    [InlineData(BzsSeverity.Error, true)]
    public void SeverityIsAssertiveOnlyForError(BzsSeverity severity, bool expected)
    {
        Assert.Equal(expected, BzsSeverityNames.IsAssertive(severity));
    }

    [Theory]
    [InlineData(BzsSurfaceLevel.Flat, "flat")]
    [InlineData(BzsSurfaceLevel.Raised, "raised")]
    [InlineData(BzsSurfaceLevel.Inset, "inset")]
    [InlineData(BzsSurfaceLevel.Elevated, "elevated")]
    [InlineData(BzsSurfaceLevel.Floating, "floating")]
    [InlineData(BzsSurfaceLevel.Modal, "modal")]
    public void SurfaceLevelMapsToItsName(BzsSurfaceLevel level, string expected)
    {
        Assert.Equal(expected, BzsSurfaceLevelNames.Name(level));
    }

    [Theory]
    [InlineData(BzsSize.ExtraSmall, "extra-small")]
    [InlineData(BzsSize.Small, "small")]
    [InlineData(BzsSize.Medium, "medium")]
    [InlineData(BzsSize.Large, "large")]
    [InlineData(BzsSize.ExtraLarge, "extra-large")]
    public void ButtonSizeMapsToItsName(BzsSize size, string expected)
    {
        Assert.Equal(expected, BzsSizeNames.Button(size));
    }

    [Fact]
    public void UndefinedEnumValuesAreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => BzsSeverityNames.Name((BzsSeverity)999));
        Assert.Throws<ArgumentOutOfRangeException>(() => BzsSeverityNames.Icon((BzsSeverity)999));
        Assert.Throws<ArgumentOutOfRangeException>(() => BzsSurfaceLevelNames.Name((BzsSurfaceLevel)999));
        Assert.Throws<ArgumentOutOfRangeException>(() => BzsSizeNames.Button((BzsSize)999));
    }
}
