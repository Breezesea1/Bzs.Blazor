using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

internal static class MaterialSceneAssertions
{
    internal static async Task WaitForSourceAsync(IPage page, ILocator panel, bool ribbon)
    {
        // The ribbon contains opaque blues above the calibration PNG's blue range.
        await page.WaitForFunctionAsync("""
            ([panel, ribbon]) => {
                const canvas = panel.closest('[data-bzs-optical-scene]')?.querySelector('canvas');
                if (!canvas?.width || !canvas.height) return false;
                const context = canvas.getContext('2d');
                const line = context.getImageData(0, Math.floor(canvas.height / 2), canvas.width, 1).data;
                const opaque = line.some((value, index) => index % 4 === 3 && value === 255);
                const brightBlue = line.some((value, index) => index % 4 === 2 && value > 190 && line[index + 1] === 255);
                if (!opaque || brightBlue !== ribbon) return false;
                if (ribbon) return true;
                // A blank fill must not count as the blue and yellow calibration pattern.
                const red = line.filter((_, index) => index % 4 === 0);
                return Math.max(...red) - Math.min(...red) > 150;
            }
            """, new object?[] { await panel.ElementHandleAsync(), ribbon });
    }
}
