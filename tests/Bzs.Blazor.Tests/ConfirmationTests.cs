using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Bzs.Blazor.Tests;

public sealed class ConfirmationTests
{
    private static readonly BzsConfirmationOptions Request = new("Ship changes?", "The review will be final.")
    {
        ConfirmText = "Ship",
        CancelText = "Keep editing",
        Color = BzsColor.Error,
    };

    [Theory]
    [InlineData("Ship", true)]
    [InlineData("Keep editing", false)]
    public async Task OnlyTheNamedActionAuthorizesAChange(string command, bool confirm)
    {
        using var context = CreateContext();
        var host = context.Render<BzsOverlayHost>();
        var dialogs = context.Services.GetRequiredService<IBzsDialogService>();
        var pending = dialogs.ConfirmAsync(Request);
        host.WaitForAssertion(() => Assert.Contains(Request.Message, host.Find("[role=dialog]").TextContent));
        host.FindAll("button").Single(b => b.TextContent.Trim() == command).Click();
        var result = await pending.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.Equal(confirm ? BzsDialogResultKind.Completed : BzsDialogResultKind.Cancelled, result.Kind);
        Assert.Equal(confirm, result.Value);
        host.WaitForAssertion(() => Assert.Empty(host.FindAll("[role=dialog]")));
    }

    [Fact]
    public async Task NavigationDismissesConfirmationsWithoutClosingAnIndependentEditor()
    {
        using var context = CreateContext();
        var host = context.Render<BzsOverlayHost>();
        var dialogs = context.Services.GetRequiredService<IBzsDialogService>();
        using var cancellation = new CancellationTokenSource();
        var editor = dialogs.ShowAsync<BzsSurface, bool>(options: new() { Title = "Draft" }, ct: cancellation.Token);
        var pending = dialogs.ConfirmAsync(Request);
        host.WaitForAssertion(() => Assert.Equal(2, host.FindAll("[role=dialog]").Count));
        await host.InvokeAsync(() => context.Services.GetRequiredService<NavigationManager>().NavigateTo("/next"));
        var result = await pending.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.False(result.Value);
        Assert.Equal(BzsDialogResultKind.Dismissed, result.Kind);
        Assert.Equal(BzsDialogDismissReason.Navigation, result.DismissReason);
        Assert.False(editor.IsCompleted);
        cancellation.Cancel();
        Assert.True((await editor).IsCancelled);
    }

    [Fact]
    public async Task DisposalAndDismissalChooseOneNonAffirmativeOutcome()
    {
        for (var i = 0; i < 32; i++)
        {
            using var coordinator = new BzsOverlayCoordinator();
            var registry = new BzsOverlayHostRegistry(coordinator);
            registry.RegisterStaticHost();
            registry.ActivateInteractiveHost();
            var pending = new BzsDialogService(coordinator, registry).ConfirmAsync(Request);
            var id = Assert.Single(coordinator.Snapshot).Id;
            var close = Task.Run(() => coordinator.Dismiss(id, BzsDialogDismissReason.CloseButton));
            var dispose = Task.Run(registry.DisposeHost);
            await Task.WhenAll(close, dispose);
            var result = await pending.WaitAsync(TimeSpan.FromSeconds(3));
            Assert.False(result.Value);
            Assert.Equal(await close ? BzsDialogResultKind.Dismissed : BzsDialogResultKind.HostDisposed, result.Kind);
            Assert.False(coordinator.Dismiss(id));
            Assert.Empty(coordinator.Snapshot);
        }
    }

    [Fact]
    public void AnUnnamedRequestCannotOpenAnInaccessibleDialog()
    {
        using var context = CreateContext();
        var host = context.Render<BzsOverlayHost>();
        var dialogs = context.Services.GetRequiredService<IBzsDialogService>();
        Assert.Throws<ArgumentException>(() => { _ = dialogs.ConfirmAsync(Request with { Title = " " }); });
        Assert.Throws<ArgumentException>(() => { _ = dialogs.ConfirmAsync(Request with { Message = "" }); });
        Assert.Empty(host.FindAll("[role=dialog]"));
    }

    private static BunitContext CreateContext()
    {
        var context = new BunitContext();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Services.AddBzsBlazor();
        return context;
    }
}
