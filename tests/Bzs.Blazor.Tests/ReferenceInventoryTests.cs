using Bzs.Blazor.Site.Client;
using Microsoft.AspNetCore.Components;

namespace Bzs.Blazor.Tests;

public sealed class ReferenceInventoryTests
{
    // Contract inventory in the 0.7.0 release. Keep this list when replacing or
    // renaming a public component, so its old link cannot silently disappear.
    private const string Original = """
        ThemeProvider Surface Icon Button Field TextInput TextArea PasswordInput NumberInput DateInput FileUpload
        Autocomplete Checkbox MultiSelect RadioGroup Select Toggle AppBar AppShell Container Divider Grid GridItem
        MainContent NavigationDrawer Spacer Stack Breadcrumbs NavItem NavMenu Pagination TabItem Tabs ContextMenu
        Menu MenuItem Popover Tooltip Dialog Drawer OverlayHost Toast Avatar Badge Chip EmptyState Message Progress
        Skeleton DataGrid DataGridColumn
        """;

    [Fact]
    public void OriginalComponentsAndAllCurrentControlsHaveUniqueStableReferenceDestinations()
    {
        var actual = DemoCatalogDestinations.ComponentReferences.Select(item => item.Route).ToArray();
        var baseline = Original.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Select(Route).ToArray();
        Assert.Equal(51, baseline.Length);
        Assert.Empty(baseline.Except(actual));
        var current = new[] { typeof(BzsButton).Assembly, typeof(Effects.BzsHalo).Assembly }
            .SelectMany(a => a.GetExportedTypes())
            .Where(type => !type.IsAbstract && typeof(IComponent).IsAssignableFrom(type) && type.Name.StartsWith("Bzs"))
            .Select(type => Route(type.Name.Split((char)96)[0][3..])).Order().ToArray();
        Assert.Equal(current, actual.Order().ToArray());
        Assert.Equal(current.Length, actual.Distinct().Count());
    }

    [Fact]
    public void ReferencesDescribeTheSameControlsAndExamplesInBothLanguages()
    {
        var original = System.Globalization.CultureInfo.CurrentUICulture;
        try
        {
            foreach (var entry in ReferenceDirectory.All)
            {
                var slug = entry.Slug;
                Assert.Equal(Route(entry.ComponentName[3..]), entry.Destination.Route);
                Assert.Same(entry, ReferenceDirectory.Find(slug));
                Assert.NotEqual(slug, entry.RelatedSlug);
                if (entry.RelatedSlug != "icon") Assert.NotNull(ReferenceDirectory.Find(entry.RelatedSlug));
                Assert.Contains("/src/Bzs.Blazor", entry.Source);
                Assert.Contains("/Components/", entry.Source);
                System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("zh-Hans");
                var zh = new[] { entry.Name, entry.Setting, entry.Usage, entry.Parameters, entry.Keyboard };
                Assert.All(zh, text => Assert.Matches(@"[\u3400-\u9fff]", text));
                System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
                var en = new[] { entry.Name, entry.Setting, entry.Usage, entry.Parameters, entry.Keyboard };
                Assert.All(en, text =>
                {
                    Assert.NotEmpty(text);
                    Assert.DoesNotMatch(@"[\u3400-\u9fff]", text);
                });
                var snippet = entry.Snippet(true, BzsThemeMode.Dark, BzsMaterial.Solid);
                Assert.Contains(entry.ComponentName, snippet);
                Assert.Contains("Alternate = true", snippet);
                Assert.DoesNotContain("Bzs.Blazor.Site", snippet);
                Assert.DoesNotContain("ReferenceExample", snippet);
                Assert.NotEqual(snippet, entry.Snippet(false, BzsThemeMode.Dark, BzsMaterial.Solid));
                Assert.Equal(entry.Api.Count, entry.Api.Select(p => p.Name).Distinct().Count());
            }
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentUICulture = original;
        }
    }

    private static string Route(string name) => "components/" +
        System.Text.RegularExpressions.Regex.Replace(name, @"([a-z0-9])([A-Z])", "$1-$2").ToLowerInvariant();
}
