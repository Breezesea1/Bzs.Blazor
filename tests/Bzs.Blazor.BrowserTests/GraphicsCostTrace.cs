using System.Text;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

internal sealed class GraphicsCostTrace(ICDPSession session, Task<string> traceStream, string path) : IAsyncDisposable
{
    internal static async Task<GraphicsCostTrace?> StartAsync(IPage page, string name)
    {
        var directory = Environment.GetEnvironmentVariable("BZS_GRAPHICS_COST_TRACE_DIR");
        if (string.IsNullOrWhiteSpace(directory)) return null;

        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, $"{DateTime.UtcNow:yyyyMMddTHHmmssfff}-{name}.json");
        var session = await page.Context.NewCDPSessionAsync(page);
        var completed = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        session.Event("Tracing.tracingComplete").OnEvent += (_, data) =>
        {
            if (data is { } payload && payload.TryGetProperty("stream", out var stream) && stream.GetString() is { } handle)
                completed.TrySetResult(handle);
            else
                completed.TrySetException(new InvalidOperationException("Chromium did not return a trace stream."));
        };
        await session.SendAsync("Tracing.start", new()
        {
            ["categories"] = "blink.user_timing,devtools.timeline",
            ["transferMode"] = "ReturnAsStream",
        });
        return new GraphicsCostTrace(session, completed.Task, path);
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            await session.SendAsync("Tracing.end");
            var handle = await traceStream.WaitAsync(TimeSpan.FromSeconds(30));
            await using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
            try
            {
                while (true)
                {
                    var payload = await session.SendAsync("IO.read", new() { ["handle"] = handle })
                        ?? throw new InvalidOperationException("Chromium returned an empty trace chunk.");
                    var data = payload.GetProperty("data").GetString()!;
                    var encoded = payload.TryGetProperty("base64Encoded", out var binary) && binary.GetBoolean();
                    await file.WriteAsync(encoded ? Convert.FromBase64String(data) : Encoding.UTF8.GetBytes(data));
                    if (payload.GetProperty("eof").GetBoolean()) break;
                }
            }
            finally
            {
                await session.SendAsync("IO.close", new() { ["handle"] = handle });
            }
        }
        finally
        {
            await session.DetachAsync();
        }
    }
}
