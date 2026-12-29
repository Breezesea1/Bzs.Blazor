using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

internal static class StructureTouch
{
    internal static async Task SwipeAsync(IPage page, double fromX, double fromY, double toX, double toY)
    {
        var session = await page.Context.NewCDPSessionAsync(page);
        try
        {
            await SendAsync("touchStart", new { x = fromX, y = fromY });
            for (var step = 1; step <= 5; step++)
            {
                var fraction = step / 5d;
                await SendAsync("touchMove", new { x = fromX + (toX - fromX) * fraction, y = fromY + (toY - fromY) * fraction });
            }
            // End the drag at rest so an immediate tap activates the control instead of braking a fling.
            await page.EvaluateAsync("""
                () => new Promise(resolve => {
                    const start = performance.now();
                    function hold(now) {
                        if (now - start >= 120) resolve();
                        else requestAnimationFrame(hold);
                    }
                    requestAnimationFrame(hold);
                })
                """);
            await SendAsync("touchEnd");
        }
        finally
        {
            await session.DetachAsync();
        }

        Task SendAsync(string type, params object[] points) => session.SendAsync("Input.dispatchTouchEvent", new()
        {
            ["type"] = type,
            ["touchPoints"] = points,
        });
    }
}
