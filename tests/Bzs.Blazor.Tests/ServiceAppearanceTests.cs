using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Bzs.Blazor.Tests;

public sealed class ServiceAppearanceTests
{
    [Fact]
    public async Task DialogStackResolvesEachAppearanceAgainstTheCurrentHostTheme()
    {
        using var context = CreateContext();
        var root = context.Render<BzsThemeProvider>(parameters => parameters
            .Add(provider => provider.Mode, BzsThemeMode.Dark)
            .Add(provider => provider.Density, BzsDensity.Comfortable)
            .AddChildContent<BzsOverlayHost>());
        var dialogs = context.Services.GetRequiredService<IBzsDialogService>();

        var first = dialogs.ShowAsync<DialogThemeProbe, string>(options: new BzsDialogOptions
        {
            Title = "Edit settings",
            Appearance = new BzsThemeOverrides { Mode = BzsThemeMode.Light },
        });
        var second = dialogs.ShowAsync<DialogThemeProbe, string>(options: new BzsDialogOptions
        {
            Title = "Confirm change",
            Appearance = new BzsThemeOverrides { Density = BzsDensity.Compact },
        });

        root.WaitForAssertion(() =>
        {
            AssertAppearance(FindDialog(root, "Edit settings"), "light", "comfortable");
            AssertAppearance(FindDialog(root, "Confirm change"), "dark", "compact");
        });
        var contents = root.FindComponents<DialogThemeProbe>();
        Assert.Equal(BzsThemeMode.Light, contents[0].Instance.Theme.EffectiveMode);
        Assert.Equal(BzsDensity.Compact, contents[1].Instance.Theme.Density);

        root.Render(parameters => parameters.Add(provider => provider.Density, BzsDensity.Compact));
        root.WaitForAssertion(() => AssertAppearance(FindDialog(root, "Edit settings"), "light", "compact"));
        Assert.Same(contents[0].Instance, root.FindComponents<DialogThemeProbe>()[0].Instance);
        Assert.Equal(BzsDensity.Compact, contents[0].Instance.Theme.Density);

        var confirmation = contents[1].Instance.Dialog;
        Assert.True(confirmation.Complete("accepted"));
        Assert.False(confirmation.Cancel());
        var outcome = await second.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(BzsDialogResultKind.Completed, outcome.Kind);
        Assert.Equal("accepted", outcome.Value);

        root.WaitForAssertion(() => Assert.Single(root.FindAll("[role=dialog]")));
        FindDialog(root, "Edit settings").QuerySelector("button")!.Click();
        var dismissed = await first.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(BzsDialogResultKind.Dismissed, dismissed.Kind);
        Assert.Equal(BzsDialogDismissReason.CloseButton, dismissed.DismissReason);

        var subsequent = dialogs.ShowAsync<DialogThemeProbe, string>(options: new BzsDialogOptions
        {
            Title = "General settings",
        });
        root.WaitForAssertion(() =>
        {
            Assert.Single(root.FindAll("[role=dialog]"));
            AssertAppearance(FindDialog(root, "General settings"), "dark", "compact");
            Assert.Equal(BzsThemeMode.Dark, root.FindComponent<DialogThemeProbe>().Instance.Theme.EffectiveMode);
        });
        Assert.True(root.FindComponent<DialogThemeProbe>().Instance.Dialog.Cancel());
        Assert.Equal(BzsDialogResultKind.Cancelled, (await subsequent.WaitAsync(TimeSpan.FromSeconds(5))).Kind);
    }

    [Fact]
    public void ToastStackResolvesEachAppearanceAgainstTheEnclosingHostScope()
    {
        using var context = CreateContext();
        var root = context.Render<BzsThemeProvider>(parameters => parameters
            .Add(provider => provider.Density, BzsDensity.Comfortable)
            .AddChildContent<BzsThemeScope>(scope => scope
                .Add(theme => theme.Mode, BzsThemeMode.Dark)
                .AddChildContent<BzsOverlayHost>()));
        var toasts = context.Services.GetRequiredService<IBzsToastService>();
        var dismissals = new List<BzsToastDismissedEventArgs>();
        toasts.ToastDismissed += (_, args) => dismissals.Add(args);

        var firstAppearance = new BzsThemeOverrides { Mode = BzsThemeMode.Light };
        var secondAppearance = new BzsThemeOverrides { Density = BzsDensity.Compact };
        var first = toasts.Show(PersistentToast("Profile saved", firstAppearance));
        var second = toasts.Show(PersistentToast("Preferences saved", secondAppearance));

        root.WaitForAssertion(() =>
        {
            AssertAppearance(FindToast(root, "Profile saved"), "light", "comfortable");
            AssertAppearance(FindToast(root, "Preferences saved"), "dark", "compact");
        });
        Assert.Equal(firstAppearance, toasts.Snapshot[0].Appearance);
        Assert.Equal(secondAppearance, toasts.Snapshot[1].Appearance);

        FindToast(root, "Profile saved").QuerySelector("button")!.Click();
        root.WaitForAssertion(() => Assert.Single(root.FindAll("[role=status]")));
        Assert.False(toasts.Dismiss(first));
        AssertAppearance(FindToast(root, "Preferences saved"), "dark", "compact");

        FindToast(root, "Preferences saved").QuerySelector("button")!.Click();
        root.WaitForAssertion(() => Assert.Empty(root.FindAll("[role=status]")));
        Assert.False(toasts.Dismiss(second));
        Assert.Collection(dismissals,
            dismissal => Assert.Equal((first, BzsToastDismissReason.Manual), (dismissal.Toast.Id, dismissal.Reason)),
            dismissal => Assert.Equal((second, BzsToastDismissReason.Manual), (dismissal.Toast.Id, dismissal.Reason)));

        toasts.Show(PersistentToast("All changes saved"));
        root.WaitForAssertion(() =>
        {
            Assert.Single(root.FindAll("[role=status]"));
            AssertAppearance(FindToast(root, "All changes saved"), "dark", "comfortable");
        });
    }

    [Fact]
    public async Task ReplacementHostResolvesRetainedToastsAndCompletesOldDialogs()
    {
        using var context = CreateContext();
        var toasts = context.Services.GetRequiredService<IBzsToastService>();
        var id = toasts.Show(PersistentToast("Upload complete"));

        var root = context.Render<BzsThemeProvider>(parameters => parameters
            .Add(provider => provider.Mode, BzsThemeMode.Dark)
            .AddChildContent<BzsOverlayHost>());
        AssertAppearance(FindToast(root, "Upload complete"), "dark", "auto");

        var dialogs = context.Services.GetRequiredService<IBzsDialogService>();
        var pending = dialogs.ShowAsync<DialogThemeProbe, string>();
        root.WaitForAssertion(() => Assert.Single(root.FindAll("[role=dialog]")));
        var oldDialog = root.FindComponent<DialogThemeProbe>().Instance.Dialog;

        root.Render(parameters => parameters.Add(provider => provider.ChildContent, (RenderFragment?)null));
        Assert.Equal(BzsDialogResultKind.HostDisposed, (await pending.WaitAsync(TimeSpan.FromSeconds(5))).Kind);
        Assert.False(oldDialog.Complete("late result"));
        Assert.Equal(id, Assert.Single(toasts.Snapshot).Id);

        root.Render(parameters => parameters
            .Add(provider => provider.Mode, BzsThemeMode.Light)
            .AddChildContent<BzsOverlayHost>());
        AssertAppearance(FindToast(root, "Upload complete"), "light", "auto");
        Assert.Empty(root.FindAll("[role=dialog]"));
    }

    private static IElement FindDialog(IRenderedComponent<BzsThemeProvider> root, string title) =>
        Assert.Single(root.FindAll("[role=dialog]"), dialog => dialog.QuerySelector("h2")?.TextContent == title);

    private static IElement FindToast(IRenderedComponent<BzsThemeProvider> root, string name) =>
        root.Find($"[role=status][aria-label='{name}']");

    private static BzsToastOptions PersistentToast(string message, BzsThemeOverrides? appearance = null) => new()
    {
        Message = message,
        AccessibleName = message,
        Duration = Timeout.InfiniteTimeSpan,
        Appearance = appearance,
    };

    private static void AssertAppearance(IElement element, string mode, string density)
    {
        Assert.Equal(mode, element.Closest("[data-bzs-theme]")?.GetAttribute("data-bzs-theme"));
        Assert.Equal(density, element.Closest("[data-bzs-density]")?.GetAttribute("data-bzs-density"));
    }

    private static BunitContext CreateContext()
    {
        var context = new BunitContext();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Services.AddBzsBlazor();
        return context;
    }

    private sealed class DialogThemeProbe : ComponentBase
    {
        [CascadingParameter]
        public BzsThemeContext Theme { get; set; } = default!;

        [CascadingParameter]
        public BzsDialogContext<string> Dialog { get; set; } = default!;
    }
}
