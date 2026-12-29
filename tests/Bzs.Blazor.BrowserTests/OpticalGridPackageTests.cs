using Xunit.Abstractions;

namespace Bzs.Blazor.BrowserTests;

public sealed class OpticalGridPackageTests(ITestOutputHelper output) : BrowserGatePageTest
{
    [OpticalGridConsumerTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task InstalledControlsPreserveTheEditAndGridContext(bool glassEnabled)
    {
        BeginBrowserGateTest(glassEnabled ? "glass" : "solid");
        var home = new Uri(Environment.GetEnvironmentVariable("BZS_PACKAGE_CONSUMER_BASE_URL")!);
        await Page.GotoAsync(new Uri(home, "optical-grid").AbsoluteUri);
        await OpticalEditJourney.RunAsync(Page, chinese: true, glassEnabled, output);
        AssertNoUnexpectedBrowserErrors("packaged optical grid edit");
    }

    private sealed class OpticalGridConsumerTheoryAttribute : TheoryAttribute
    {
        public OpticalGridConsumerTheoryAttribute()
        {
            if (Environment.GetEnvironmentVariable("BZS_EFFECTS_PACKAGE_COMBINATION") is not ("core" or "combined"))
            {
                Skip = "Requires the package-only optical grid consumer.";
            }
        }
    }
}
