using Bunit;
using Microsoft.AspNetCore.Components;

namespace Bzs.Blazor.Tests;

public sealed class CollectionCascaderTests
{
    [Fact]
    public async Task AChoiceExtendsAnAcceptedPathWithNoDescendantYet()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        IReadOnlyList<string> accepted = new[] { "west" };
        IReadOnlyList<string>? request = null;
        var render = context.Render<BzsCascader>(parameters => parameters
            .Add(cascader => cascader.LevelLabels, new[] { "Region", "Team" })
            .Add(cascader => cascader.RootOptions, Options("west"))
            .Add(cascader => cascader.OptionsProvider, (IReadOnlyList<string> _, CancellationToken _) =>
                ValueTask.FromResult(Options("studio")))
            .Add(cascader => cascader.Value, accepted)
            .Add(cascader => cascader.ValueExpression, () => accepted)
            .Add(cascader => cascader.ValueChanged, (IReadOnlyList<string> value) => { request = value; }));

        await render.FindAll("select")[1].ChangeAsync(new ChangeEventArgs { Value = "studio" });
        Assert.Equal(new[] { "west", "studio" }, request);
    }

    [Fact]
    public async Task AParentSuppliedAfterTheCallbackPublishesItsVerifiedChoices()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        IReadOnlyList<string> accepted = new[] { "old" };
        IReadOnlyList<string>? request = null;
        var render = context.Render<BzsCascader>(parameters => parameters
            .Add(cascader => cascader.LevelLabels, new[] { "Region", "Team" })
            .Add(cascader => cascader.RootOptions, Options("old", "new"))
            .Add(cascader => cascader.OptionsProvider, (IReadOnlyList<string> prefix, CancellationToken _) =>
                ValueTask.FromResult(Options(prefix[0] == "old" ? "original" : "fresh")))
            .Add(cascader => cascader.Value, accepted)
            .Add(cascader => cascader.ValueExpression, () => accepted)
            .Add(cascader => cascader.ValueChanged, (IReadOnlyList<string> value) => { request = value; }));

        await render.Find("select").ChangeAsync(new ChangeEventArgs { Value = "new" });
        Assert.Contains("original", render.FindAll("select")[1].TextContent);
        accepted = Assert.IsAssignableFrom<IReadOnlyList<string>>(request);
        render.Render(parameters => parameters.Add(cascader => cascader.Value, accepted));
        Assert.Contains("fresh", render.FindAll("select")[1].TextContent);
        Assert.DoesNotContain("original", render.FindAll("select")[1].TextContent);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task LatestParentOwnsOptionsAndRetainsOnlyTheStillValidPrefix(bool lateFailure)
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        var accepted = (IReadOnlyList<string>)new[] { "old", "shared", "original" };
        var requests = new List<IReadOnlyList<string>>();
        var slow = new TaskCompletionSource<IReadOnlyList<BzsSelectOption<string>>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var current = new TaskCompletionSource<IReadOnlyList<BzsSelectOption<string>>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var cancelled = CancellationToken.None;
        var render = context.Render<BzsCascader>(parameters => parameters
            .Add(cascader => cascader.Label, "Location")
            .Add(cascader => cascader.LevelLabels, new[] { "Region", "District", "Site" })
            .Add(cascader => cascader.RootOptions, Options("old", "slow", "current"))
            .Add(cascader => cascader.Value, accepted)
            .Add(cascader => cascader.ValueExpression, () => accepted)
            .Add(cascader => cascader.ValueChanged, (IReadOnlyList<string> path) => requests.Add(path))
            .Add(cascader => cascader.OptionsProvider, LoadAsync));

        render.WaitForAssertion(() => Assert.Contains("original", render.FindAll("select")[2].TextContent));
        var formerUpdate = render.FindAll("select")[0].ChangeAsync(new ChangeEventArgs { Value = "slow" });
        var latestUpdate = render.FindAll("select")[0].ChangeAsync(new ChangeEventArgs { Value = "current" });
        current.SetResult(Options("shared", "alternate"));
        await latestUpdate;
        Assert.True(cancelled.IsCancellationRequested);
        var proposed = Assert.Single(requests);
        Assert.Equal(new[] { "current", "shared" }, proposed);
        // The consumer declines and the accepted path remains available.
        Assert.Equal(new[] { "old", "shared", "original" }, accepted);
        Assert.Contains("original", render.FindAll("select")[2].TextContent);
        if (lateFailure) slow.SetException(new InvalidOperationException("former lookup failed"));
        else slow.SetResult(Options("obsolete"));
        await formerUpdate;
        Assert.Single(requests);
        Assert.DoesNotContain("obsolete", render.Markup);
        Assert.Null(render.FindAll("[role=alert]").SingleOrDefault());

        ValueTask<IReadOnlyList<BzsSelectOption<string>>> LoadAsync(IReadOnlyList<string> prefix, CancellationToken token)
        {
            if (prefix.Count == 2)
            {
                return ValueTask.FromResult(Options(prefix[0] == "old" ? "original" : "replacement"));
            }
            if (prefix[0] == "slow")
            {
                cancelled = token;
                return new(slow.Task);
            }
            return prefix[0] == "current"
                ? new(current.Task)
                : ValueTask.FromResult(Options("shared"));
        }
    }

    private static IReadOnlyList<BzsSelectOption<string>> Options(params string[] values) =>
        values.Select(value => new BzsSelectOption<string>(value, value)).ToArray();
}
