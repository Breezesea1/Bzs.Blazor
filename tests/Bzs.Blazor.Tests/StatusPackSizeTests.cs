namespace Bzs.Blazor.Tests;

public sealed class StatusPackSizeTests
{
    [Theory]
    [InlineData("BzsAvatarSize")]
    [InlineData("BzsSkeletonSize")]
    [InlineData("BzsMessageSeverity")]
    [InlineData("BzsToastSeverity")]
    public void LegacyAppearanceEnumsAreAbsentFromTheLibrary(string name)
    {
        Assert.Null(typeof(BzsSize).Assembly.GetType($"Bzs.Blazor.{name}"));
    }

    [Theory]
    [InlineData(typeof(BzsAvatar))]
    [InlineData(typeof(BzsSkeleton))]
    public void StatusPrimitiveUsesTheSharedSizeScale(Type component)
    {
        Assert.Equal(typeof(BzsSize), component.GetProperty("Size")!.PropertyType);
    }
}
