using Bunit;

namespace Bzs.Blazor.Tests;

public sealed class StatusPackTaskTests
{
    [Fact]
    public async Task AFailedTaskRequestsRetryOnceAndWaitsForTheAppToAcceptItsResult()
    {
        await using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var attempts = 0;
        var cut = context.Render<BzsTaskStatus>(parameters => parameters
            .Add(status => status.State, BzsTaskStatusState.Failed)
            .Add(status => status.Message, "Could not publish the report")
            .Add(status => status.RetryText, "Retry publishing")
            .Add(status => status.RetryRequested, async () =>
            {
                attempts++;
                await completion.Task;
            }));

        Assert.Equal("Could not publish the report", cut.Find("[role=alert]").TextContent.Trim());
        var retry = cut.Find("button").ClickAsync(new());
        cut.WaitForAssertion(() => Assert.Equal(1, attempts));
        try
        {
            await cut.Find("button").ClickAsync(new());
            Assert.Equal(1, attempts);
        }
        finally
        {
            completion.SetResult();
            await retry;
        }

        Assert.Equal("Could not publish the report", cut.Find("[role=alert]").TextContent.Trim());
        cut.Render(parameters => parameters
            .Add(status => status.State, BzsTaskStatusState.Succeeded)
            .Add(status => status.Message, "Publication complete")
            .Add(status => status.ResultContent, "Download report"));
        Assert.Equal("Publication complete", cut.Find("[role=status]").TextContent.Trim());
        Assert.Empty(cut.Find("[role=alert]").TextContent.Trim());
        Assert.Contains("Download report", cut.Markup, StringComparison.Ordinal);
        Assert.Empty(cut.FindAll("button"));
    }
}
