using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

public sealed partial class MaterialPackageTests : BrowserGatePageTest
{
    [MaterialConsumerTheory]
    [InlineData("typed", false)]
    [InlineData("external", false)]
    [InlineData("typed", true)]
    [InlineData("external", true)]
    public async Task InstalledExportsMatchThePreviewUnderTheHostStylePolicy(string kind, bool ribbon)
    {
        BeginBrowserGateTest(ribbon ? $"{kind}-ribbon" : kind);
        var home = new Uri(Environment.GetEnvironmentVariable("BZS_PACKAGE_CONSUMER_BASE_URL")!);
        var background = ribbon ? "?ribbon=true" : string.Empty;
        var url = new Uri(home, $"exports/{kind}{background}").AbsoluteUri;
        var response = await Page.GotoAsync(url);
        Assert.NotNull(response);
        var policies = (await Page.Context.APIRequest.GetAsync(url)).Headers["content-security-policy"];
        var policy = StylePolicy(policies);
        if (kind == "typed")
        {
            Assert.StartsWith("style-src 'self' 'nonce-", policy, StringComparison.Ordinal);
            await Expect(Page.Locator("style[nonce]")).ToHaveCountAsync(2);
        }
        else
        {
            Assert.Equal("style-src 'self'", policy);
            await Expect(Page.Locator("style[nonce]")).ToHaveCountAsync(0);
        }

        await Expect(Page.GetByText("Exports interactive", new() { Exact = true })).ToBeVisibleAsync();
        var panels = Page.GetByRole(AriaRole.Region, new() { Name = "Project draft" });
        await Expect(panels).ToHaveCountAsync(2);
        var fields = Page.GetByRole(AriaRole.Textbox, new() { Name = "Project name" });
        var saves = Page.GetByRole(AriaRole.Button, new() { Name = "Save draft" });
        var restore = Page.GetByRole(AriaRole.Button, new() { Name = "Restore" });
        await Expect(fields).ToHaveCountAsync(2);
        Assert.NotEqual(await fields.First.GetAttributeAsync("id"), await fields.Last.GetAttributeAsync("id"));
        for (var i = 0; i < 2; i++)
        {
            var panel = panels.Nth(i);
            await Expect(panel).ToHaveCSSAsync("--bzs-glass-refraction", "20px");
            await Expect(panel).ToHaveCSSAsync("backdrop-filter", "none");
            await MaterialSceneAssertions.WaitForSourceAsync(Page, panel, ribbon);
            // A bare surface with no supplied source cannot vary its optical sample this way.
            await Page.WaitForFunctionAsync("""
                panel => [...panel.querySelectorAll('canvas')].some(canvas => {
                    if (!canvas.width || !canvas.height) return false;
                    const context = canvas.getContext('2d');
                    if (!context) return false;
                    const line = context.getImageData(0, Math.floor(canvas.height / 2), canvas.width, 1).data;
                    const reds = line.filter((_, index) => index % 4 === 0);
                    return Math.max(...reds) - Math.min(...reds) > 12;
                })
                """, await panel.ElementHandleAsync());
            var button = saves.Nth(i);
            await Expect(button).ToHaveCSSAsync("background-color", i == 0 ? "rgb(33, 82, 142)" : "rgb(222, 209, 255)");
            await Expect(button).ToHaveCSSAsync("font-size", "16px");
            await Expect(button).ToHaveCSSAsync("border-radius", "14px");
            await Expect(button).ToHaveCSSAsync("transition-duration", "0s");
            await Expect(button).ToHaveCSSAsync("min-height", "44px");
            await Expect(restore.Nth(i)).ToHaveCSSAsync("color", i == 0 ? "rgb(33, 82, 142)" : "rgb(222, 209, 255)");
            var input = fields.Nth(i);
            await input.FillAsync("Independent");
            await button.ClickAsync();
            await input.FillAsync("Uncommitted");
            await restore.Nth(i).ClickAsync();
            await Expect(input).ToHaveValueAsync("Independent");
        }
        AssertNoUnexpectedBrowserErrors("exported project theme");
    }

    [MaterialConsumerTheory]
    [InlineData("typed")]
    [InlineData("external")]
    public async Task ScopedExportKeepsBrandAcrossModeChangesAndIsolatesNestedProviders(string kind)
    {
        BeginBrowserGateTest(kind);
        var home = new Uri(Environment.GetEnvironmentVariable("BZS_PACKAGE_CONSUMER_BASE_URL")!);
        var url = new Uri(home, $"exports/{kind}?scopes=true").AbsoluteUri;
        var response = await Page.GotoAsync(url);
        Assert.NotNull(response);
        if (kind == "external")
        {
            var policies = (await Page.Context.APIRequest.GetAsync(url)).Headers["content-security-policy"];
            Assert.Equal("style-src 'self'", StylePolicy(policies));
        }

        await Expect(Page.GetByText("Exports interactive", new() { Exact = true })).ToBeVisibleAsync();

        const string lightBrand = "rgb(33, 82, 142)";
        const string darkBrand = "rgb(222, 209, 255)";
        const string builtInDark = "rgb(152, 206, 228)";
        var scoped = Page.GetByRole(AriaRole.Button, new() { Name = "Scoped action" });
        var parent = Page.GetByRole(AriaRole.Button, new() { Name = "Parent action" });
        var independent = Page.GetByRole(AriaRole.Button, new() { Name = "Independent action" });

        await Expect(parent).ToHaveCSSAsync("background-color", lightBrand);
        await Expect(scoped).ToHaveCSSAsync("background-color", darkBrand);
        await Expect(scoped).ToHaveCSSAsync("border-radius", "14px");
        await Expect(independent).ToHaveCSSAsync("background-color", builtInDark);
        await Expect(independent).ToHaveCSSAsync("border-radius", "10px");

        await Page.GetByRole(AriaRole.Button, new() { Name = "Inherit parent mode" }).ClickAsync();
        await Expect(scoped).ToHaveCSSAsync("background-color", lightBrand);
        await Expect(scoped).ToHaveCSSAsync("border-radius", "14px");

        await Page.GetByRole(AriaRole.Button, new() { Name = "Set parent to dark" }).ClickAsync();
        await Expect(parent).ToHaveCSSAsync("background-color", darkBrand);
        await Expect(scoped).ToHaveCSSAsync("background-color", darkBrand);
        await Expect(scoped).ToHaveCSSAsync("border-radius", "14px");
        await Expect(independent).ToHaveCSSAsync("background-color", builtInDark);
        await Expect(independent).ToHaveCSSAsync("border-radius", "10px");
        AssertNoUnexpectedBrowserErrors("scoped project theme");
    }

    private static string StylePolicy(string policies) =>
        Assert.Single(policies.Split([',', ';'], StringSplitOptions.TrimEntries),
            value => value.StartsWith("style-src ", StringComparison.Ordinal));

    private sealed class MaterialConsumerTheoryAttribute : TheoryAttribute
    {
        public MaterialConsumerTheoryAttribute()
        {
            if (Environment.GetEnvironmentVariable("BZS_EFFECTS_PACKAGE_COMBINATION") != "core")
            {
                Skip = "Requires the package-only consumer with generated Material Lab exports.";
            }
        }
    }
}
