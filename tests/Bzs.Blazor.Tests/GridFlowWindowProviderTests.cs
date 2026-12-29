using System.Collections.Concurrent;
using Bunit;
using Bunit.JSInterop;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

namespace Bzs.Blazor.Tests;

public sealed class GridFlowWindowProviderTests
{
    [Fact]
    public async Task OnlyTheCurrentWindowCanReplaceAcceptedRowsAndRetryKeepsItsBounds()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        var provider = new WindowProvider();
        var failures = new List<Exception>();
        var grid = context.Render<BzsDataGrid<int>>(p => p
            .Add(g => g.Provider, provider)
            .Add(g => g.ProviderFailed, failures.Add)
            .Add(g => g.ItemKey, row => row)
            .Add(g => g.Virtualization, new BzsGridVirtualization(240, 40, 2))
            .Add(g => g.ChildContent, Column));

        var first = GetCall(0);
        Assert.Equal(new BzsDataGridWindow(0, 11), first.Request.Window);
        first.Succeed(10_000);
        grid.WaitForAssertion(() => Assert.Equal("1", FirstId(grid)));

        await grid.InvokeAsync(() => grid.Instance.ReportViewportAsync(5_000, 7, 0));
        var staleSuccess = GetCall(1);
        Assert.Equal(4_998, staleSuccess.Request.Window!.StartIndex);
        await grid.InvokeAsync(() => grid.Instance.ReportViewportAsync(9_990, 7, 0));
        var staleFailure = GetCall(2);
        Assert.True(staleSuccess.Cancellation.IsCancellationRequested);

        grid.Render(p => p.Add(g => g.Query, new BzsGridQuery(searchText: "filtered")));
        var filtered = GetCall(3);
        Assert.Equal(0, filtered.Request.Window!.StartIndex);
        Assert.Equal("filtered", filtered.Request.SearchText);
        Assert.True(staleFailure.Cancellation.IsCancellationRequested);
        staleSuccess.Succeed(10_000);
        staleFailure.Fail();
        filtered.Succeed(10_000);
        grid.WaitForAssertion(() =>
        {
            Assert.Equal("false", grid.Find("table").GetAttribute("aria-busy"));
            Assert.Equal("1", FirstId(grid));
        });
        Assert.Empty(failures);

        await grid.InvokeAsync(() => grid.Instance.ReportViewportAsync(9_998, 7, 1));
        var last = GetCall(4);
        Assert.Equal(9_996, last.Request.Window!.StartIndex);
        last.Fail();
        grid.WaitForAssertion(() => Assert.Contains("Data could not be loaded", grid.Find("[role='alert']").TextContent));
        Assert.Single(failures);
        Assert.Equal("1", FirstId(grid));

        await grid.Find("[role='alert'] button").ClickAsync(new MouseEventArgs());
        var retry = GetCall(5);
        Assert.Equal(last.Request.Window, retry.Request.Window);
        retry.Succeed(10_000);
        grid.WaitForAssertion(() => Assert.Equal(["9997", "9998", "9999", "10000"], Ids(grid)));
        Assert.Empty(grid.FindAll("[role='alert']"));
        await grid.InvokeAsync(() => grid.Instance.ReportViewportAsync(9_998, 7, 1));
        Assert.Equal(6, provider.Requests.Count);

        Pending GetCall(int index)
        {
            grid.WaitForAssertion(() => Assert.Equal(index + 1, provider.Requests.Count));
            return provider.Requests.ToArray()[index];
        }
    }

    private static string FirstId(IRenderedComponent<BzsDataGrid<int>> grid) => Ids(grid)[0];

    private static string[] Ids(IRenderedComponent<BzsDataGrid<int>> grid) =>
        grid.FindAll("tbody tr[aria-rowindex] td").Select(td => td.TextContent.Trim()).ToArray();

    private static readonly RenderFragment Column = builder =>
    {
        builder.OpenComponent<BzsDataGridColumn<int>>(0);
        builder.AddComponentParameter(1, "Key", "id");
        builder.AddComponentParameter(2, "Title", "ID");
        builder.AddComponentParameter(3, "ValueSelector", (Func<int, object?>)(row => row));
        builder.CloseComponent();
    };

    private sealed class Pending(BzsDataGridRequest request, CancellationToken cancellation)
    {
        public BzsDataGridRequest Request { get; } = request;
        public CancellationToken Cancellation { get; } = cancellation;
        public TaskCompletionSource<BzsDataGridResult<int>> Completion { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void Succeed(int total)
        {
            var window = Request.Window!;
            var length = Math.Min(window.Count, total - window.StartIndex);
            Completion.SetResult(new BzsDataGridResult<int>(Enumerable.Range(window.StartIndex + 1, length).ToArray(), total));
        }

        public void Fail() => Completion.SetException(new IOException("The window could not be loaded."));
    }

    private sealed class WindowProvider : IBzsDataGridProvider<int>
    {
        public ConcurrentQueue<Pending> Requests { get; } = new();

        public ValueTask<BzsDataGridResult<int>> GetItemsAsync(
            BzsDataGridRequest request, CancellationToken cancellationToken)
        {
            var call = new Pending(request, cancellationToken);
            Requests.Enqueue(call);
            return new(call.Completion.Task);
        }
    }
}
