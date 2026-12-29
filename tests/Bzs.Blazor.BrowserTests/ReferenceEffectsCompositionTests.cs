using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

public sealed partial class ReferenceEffectsTests
{
    [Fact]
    public async Task AcceptedDestinationReceivesFocusWhenTheTransitionModuleArrivesLate()
    {
        BeginBrowserGateTest();
        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        var requested = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await Page.RouteAsync("**/BzsPageTransition*.razor.js*", async route =>
        {
            requested.TrySetResult();
            await release.Task;
            await route.ContinueAsync();
        });
        var preview = await OpenAsync(server.Urls, "page-transition", "Page transition");
        var details = preview.GetByRole(AriaRole.Heading, new() { Name = "Project details" });
        try
        {
            await requested.Task.WaitAsync(TimeSpan.FromSeconds(10));
            await preview.GetByRole(AriaRole.Button, new() { Name = "Open details" }).PressAsync("Enter");
            await Expect(details).ToBeVisibleAsync();
        }
        finally
        {
            release.TrySetResult();
        }

        await Expect(details).ToBeFocusedAsync();
        AssertNoUnexpectedBrowserErrors("navigation during transition activation");
    }

    [Fact]
    public async Task ComposedEntranceReportsCompletionForEachPreset()
    {
        BeginBrowserGateTest();
        var preview = await OpenAsync(server.Urls, "effect", "Effect composition");
        var replay = preview.GetByRole(AriaRole.Button, new() { Name = "Replay entrance" });
        await Expect(preview.GetByText("Halo and fade", new() { Exact = true })).ToBeVisibleAsync();
        await replay.PressAsync("Enter");
        await Expect(preview.GetByRole(AriaRole.Status)).ToHaveTextAsync("Completed replay · 1");
        await SetAlternateAsync("Use a sliding entrance");
        await Expect(preview.GetByText("Edge and slide", new() { Exact = true })).ToBeVisibleAsync();
        await replay.PressAsync("Space");
        await Expect(preview.GetByRole(AriaRole.Status)).ToHaveTextAsync("Completed replay · 2");
        AssertNoUnexpectedBrowserErrors("effect composition reference");
    }

    [Fact]
    public async Task TextRemainsReadableAcrossTreatments()
    {
        BeginBrowserGateTest();
        var preview = await OpenAsync(server.Urls, "effect-text", "Effect text");
        var text = preview.GetByRole(AriaRole.Textbox, new() { Name = "Heading text" });
        var result = preview.GetByRole(AriaRole.Heading, new() { Level = 3 });
        await text.FillAsync("Morning tide");
        await Expect(result).ToHaveTextAsync("Morning tide");
        await SetAlternateAsync("Type the heading");
        await Expect(text).ToHaveValueAsync("Morning tide");
        await text.FillAsync("Evening tide");
        await Expect(result).ToHaveTextAsync("Evening tide");
        AssertNoUnexpectedBrowserErrors("effect text reference");
    }

    [Fact]
    public async Task StatusAnnouncesUploadSuccessAndFailure()
    {
        BeginBrowserGateTest();
        var preview = await OpenAsync(server.Urls, "effect-status", "Effect status");
        var status = preview.GetByRole(AriaRole.Status);
        await Expect(status).ToHaveTextAsync("Ready to upload");
        await preview.GetByRole(AriaRole.Button, new() { Name = "Start upload" }).PressAsync("Enter");
        await Expect(status).ToHaveTextAsync("Uploading");
        await preview.GetByRole(AriaRole.Button, new() { Name = "Finish upload" }).PressAsync("Space");
        await Expect(status).ToHaveTextAsync("Upload complete");
        await SetAlternateAsync("Simulate an upload failure");
        await preview.GetByRole(AriaRole.Button, new() { Name = "Start upload" }).PressAsync("Enter");
        await preview.GetByRole(AriaRole.Button, new() { Name = "Finish upload" }).PressAsync("Space");
        await Expect(status).ToHaveTextAsync("Upload failed. Try again.");
        AssertNoUnexpectedBrowserErrors("effect status reference");
    }

    [Fact]
    public async Task HaloFollowsItsThemeScopeAndKeepsTheChildAction()
    {
        BeginBrowserGateTest();
        var preview = await OpenAsync(server.Urls, "halo", "Halo");
        var halo = preview.GetByRole(AriaRole.Group, new() { Name = "Reading list highlight" });
        var currentShadow = await halo.EvaluateAsync<string>("card => getComputedStyle(card).boxShadow");
        await SetAlternateAsync("Use a dark reading card");
        await Expect(halo).Not.ToHaveCSSAsync("box-shadow", currentShadow);
        await halo.GetByRole(AriaRole.Button, new() { Name = "Pin reading list" }).PressAsync("Enter");
        await Expect(halo.GetByRole(AriaRole.Status)).ToHaveTextAsync("Reading list pinned");
        AssertNoUnexpectedBrowserErrors("halo reference");
    }

    [Fact]
    public async Task TransitionMovesFocusToTheNewSceneWithReducedMotion()
    {
        BeginBrowserGateTest();
        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        var preview = await OpenAsync(server.Urls, "page-transition", "Page transition");
        await Expect(preview.GetByRole(AriaRole.Heading, new() { Name = "Project summary" })).ToBeVisibleAsync();
        await preview.GetByRole(AriaRole.Button, new() { Name = "Open details" }).PressAsync("Enter");
        await Expect(preview.GetByRole(AriaRole.Heading, new() { Name = "Project details" })).ToBeFocusedAsync();
        await SetAlternateAsync("Use a ripple transition");
        await preview.GetByRole(AriaRole.Button, new() { Name = "Open summary" }).PressAsync("Space");
        await Expect(preview.GetByRole(AriaRole.Heading, new() { Name = "Project summary" })).ToBeFocusedAsync();
        AssertNoUnexpectedBrowserErrors("page transition reference");
    }
}
