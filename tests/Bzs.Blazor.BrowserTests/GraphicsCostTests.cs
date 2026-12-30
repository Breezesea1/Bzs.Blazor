using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Bzs.Blazor.Site.Client;
using Microsoft.Playwright;
using Xunit.Abstractions;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed partial class GraphicsCostTests(DemoServerFixture server, ITestOutputHelper output)
{
    private const int SampleMilliseconds = 2_500;
    private const int Repetitions = 5;

    [GraphicsCostFact]
    public async Task MaterialLabMeasuresMovingAndSettledPointer()
    {
        await RunAsync(async (page, traffic) =>
        {
            await OpenAsync(page, DemoCatalogDestinations.MaterialLab);
            var save = Button(page, "Save draft");
            var cancel = Button(page, "Cancel edits");
            await Assertions.Expect(save).ToBeEnabledAsync();
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            var quality = Select(page, "Glass quality");
            await quality.SelectOptionAsync("Advanced");
            await Select(page, "Background").SelectOptionAsync(new SelectOptionValue { Label = "Calibration stripes" });
            await MaterialSceneAssertions.WaitForSourceAsync(page, page.GetByTestId("material-preview-panel"), ribbon: false);
            await Select(page, "Colour scheme").SelectOptionAsync("Light");
            await save.ScrollIntoViewIfNeededAsync();
            var from = (await cancel.BoundingBoxAsync())!;
            var to = (await save.BoundingBoxAsync())!;
            var motion = Select(page, "Motion");
            var observations = new List<Observation>();
            for (var run = 1; run <= Repetitions; run++)
            {
                foreach (var mode in run % 2 == 0 ? new[] { "Off", "Smooth" } : new[] { "Smooth", "Off" })
                {
                    await motion.SelectOptionAsync(mode);
                    await Assertions.Expect(page.GetByTestId("material-theme"))
                        .ToHaveAttributeAsync("data-bzs-motion", mode.ToLowerInvariant());
                    // Settle after changing settings or scrolling, outside the timed sample.
                    await Task.Delay(750);
                    var moving = await SampleAsync(page, traffic, $"light-{mode}-moving-{run}",
                        () => MoveBetweenAsync(page, from, to));
                    await Task.Delay(750);
                    var settled = await SampleAsync(page, traffic, $"light-{mode}-settled-{run}");
                    observations.AddRange([moving, settled]);
                }
            }

            Assert.All(observations, sample =>
            {
                Assert.Equal(0, sample.Traffic.Requests);
                Assert.Equal(0, sample.Traffic.WebSockets);
            });
            Assert.All(observations.Where(sample => sample.Label.Contains("moving", StringComparison.Ordinal)),
                sample =>
                {
                    // A SignalR heartbeat may fall in the sample. A server message per
                    // pointer move or per animation frame must still fail the probe.
                    var moves = ReadInt(sample.Browser, "pointerMoves");
                    Assert.True(moves > 0, sample.Label);
                    Assert.True(sample.Traffic.Sent < moves, sample.Label);
                    Assert.True(sample.Traffic.Sent < ReadInt(sample.Browser.GetProperty("frames"), "count"), sample.Label);
                });
            Assert.All(observations.Where(sample => sample.Label.Contains("Smooth-moving", StringComparison.Ordinal)),
                sample => Assert.True(ReadInt(sample.Browser, "lightWrites") > 0, sample.Label));
            Assert.All(observations.Where(sample => sample.Label.Contains("settled", StringComparison.Ordinal)),
                sample =>
                {
                    Assert.Equal(0, ReadInt(sample.Browser, "lightWrites"));
                    Assert.Equal(0, ReadInt(sample.Browser, "pageFrameRequests"));
                });
        });
    }

    [GraphicsCostFact]
    public async Task OpticalBackgroundReusesEachSourceFrameAcrossTwoPanels()
    {
        await RunAsync(async (page, traffic) =>
        {
            await OpenAsync(page, DemoCatalogDestinations.ThemeFoundation);
            var scene = page.GetByRole(AriaRole.Region, new() { Name = "Optical backgrounds", Exact = true });
            var edit = scene.GetByTestId("optical-edit-panel");
            var review = scene.GetByTestId("optical-review-panel");
            await Select(scene, "Background source").SelectOptionAsync("canvas");
            var advance = Button(scene, "Advance frame");
            await Assertions.Expect(advance).ToBeEnabledAsync();
            await advance.ScrollIntoViewIfNeededAsync();
            await Assertions.Expect(edit).ToHaveCSSAsync("backdrop-filter", "none");
            await Assertions.Expect(review).ToHaveCSSAsync("backdrop-filter", "none");
            await advance.PressAsync("Enter");
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            await Task.Delay(750);

            var mounted = await SnapshotAsync(page, "optical-mounted");
            Assert.Equal(1, ReadInt(mounted, "liveContexts"));
            for (var run = 1; run <= 3; run++)
            {
                var active = await SampleAsync(page, traffic, $"optical-publish-{run}", async () =>
                {
                    for (var frame = 0; frame < 8; frame++)
                    {
                        await advance.PressAsync("Enter");
                        await Task.Delay(190);
                    }
                });
                var idle = await SampleAsync(page, traffic, $"optical-idle-{run}");
                Assert.Equal(8, ReadInt(active.Browser, "textureUploads"));
                Assert.Equal(16, ReadInt(active.Browser, "draws"));
                Assert.Equal(0, ReadInt(idle.Browser, "textureUploads"));
                Assert.Equal(0, ReadInt(idle.Browser, "draws"));
            }

            var id = ReadInt(mounted.GetProperty("renderers").EnumerateArray().Single(renderer =>
                renderer.GetProperty("live").GetBoolean()), "id");
            var lossSupported = await ChangeContextAsync(page, id, restore: false);
            output.WriteLine($"graphics-cost core optics, WEBGL_lose_context: {lossSupported}");
            if (lossSupported)
            {
                await Assertions.Expect(edit).ToHaveCSSAsync("backdrop-filter", "blur(18px) saturate(1.35)");
                await Assertions.Expect(review).ToHaveCSSAsync("backdrop-filter", "blur(18px) saturate(1.35)");
                await SnapshotAsync(page, "optical-lost");
                Assert.True(await ChangeContextAsync(page, id, restore: true));
                await Assertions.Expect(edit).ToHaveCSSAsync("backdrop-filter", "none");
                await Assertions.Expect(review).ToHaveCSSAsync("backdrop-filter", "none");
                await SnapshotAsync(page, "optical-restored");
            }

            await PageLink(page, "Releases").ClickAsync();
            await Assertions.Expect(scene).ToHaveCountAsync(0);
            await page.WaitForFunctionAsync("() => window.graphicsCost.snapshot().liveContexts === 0");
            var released = await SnapshotAsync(page, "optical-left");
            Assert.Equal(mounted.GetProperty("timeOrigin").GetDouble(), released.GetProperty("timeOrigin").GetDouble());
            Assert.Equal(0, ReadInt(released, "liveHandles"));
        });
    }

    private Task OpenAsync(IPage page, DemoCatalogDestination destination) =>
        page.GotoAsync(server.Urls.To(destination, DemoDestinationUrls.English));

    private static ILocator Select(IPage root, string name) =>
        root.GetByRole(AriaRole.Combobox, new() { Name = name, Exact = true });

    private static ILocator Select(ILocator root, string name) =>
        root.GetByRole(AriaRole.Combobox, new() { Name = name, Exact = true });

    private static ILocator Button(IPage root, string name) =>
        root.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });

    private static ILocator Button(ILocator root, string name) =>
        root.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });

    private static int ReadInt(JsonElement record, string name) => record.GetProperty(name).GetInt32();

    private static async Task MoveBetweenAsync(IPage page, LocatorBoundingBoxResult from, LocatorBoundingBoxResult to)
    {
        var clock = Stopwatch.StartNew();
        for (var step = 0; ; step++)
        {
            var due = TimeSpan.FromMilliseconds(33 * step);
            if (due.TotalMilliseconds >= SampleMilliseconds || clock.ElapsedMilliseconds >= SampleMilliseconds) return;
            var delay = due - clock.Elapsed;
            if (delay > TimeSpan.Zero) await Task.Delay(delay);
            var fraction = (1 - Math.Cos(step * Math.PI / 15)) / 2;
            await page.Mouse.MoveAsync(
                (float)((from.X + from.Width / 2) * (1 - fraction) + (to.X + to.Width / 2) * fraction),
                (float)((from.Y + from.Height / 2) * (1 - fraction) + (to.Y + to.Height / 2) * fraction));
        }
    }

    private async Task<Observation> SampleAsync(IPage page, TrafficWatch traffic, string label, Func<Task>? action = null)
    {
        var before = traffic.Read();
        var recording = page.EvaluateAsync<JsonElement>(
            "([label, duration]) => window.graphicsCost.sample(label, duration)", new object[] { label, SampleMilliseconds });
        if (action is not null) await Task.WhenAll(recording, action());
        var browser = await recording;
        var observation = new Observation(label, browser, traffic.Read() - before);
        output.WriteLine($"graphics-cost sample {JsonSerializer.Serialize(observation)}");
        Assert.True(ReadInt(browser.GetProperty("frames"), "count") > 1, label);
        return observation;
    }

    private async Task RunAsync(Func<IPage, TrafficWatch, Task> measure, [CallerMemberName] string caseName = "")
    {
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new()
        {
            Headless = true,
            Args = ["--use-angle=swiftshader", "--enable-unsafe-swiftshader"],
        });
        await using var context = await browser.NewContextAsync(new()
        {
            ViewportSize = new() { Width = 1440, Height = 1000 },
            DeviceScaleFactor = 1,
            Locale = "en-US",
            ColorScheme = ColorScheme.Light,
            ReducedMotion = ReducedMotion.NoPreference,
        });
        var page = await context.NewPageAsync();
        var probePath = Path.Combine(RepositoryLayout.Root, "tests", "Bzs.Blazor.BrowserTests", "GraphicsCostProbe.js");
        await using var trace = await GraphicsCostTrace.StartAsync(page, caseName);
        var traceDraws = trace is null ? "false" : "true";
        await page.AddInitScriptAsync($"window.graphicsCostTraceDraws = {traceDraws};\n{await File.ReadAllTextAsync(probePath)}");
        var traffic = new TrafficWatch(page);
        output.WriteLine($"Chromium {browser.Version}, headless SwiftShader, 1440 × 1000 CSS px at DPR 1");
        try
        {
            await measure(page, traffic);
        }
        finally
        {
            output.WriteLine($"graphics-cost traffic {JsonSerializer.Serialize(new { totals = traffic.Read(), effectsPaths = traffic.EffectsPaths })}");
        }
    }

    private sealed record Observation(string Label, JsonElement Browser, Traffic Traffic);

    private readonly record struct Traffic(int Requests, int EffectsRequests, int WebSockets, int Sent, int Received)
    {
        public static Traffic operator -(Traffic value, Traffic start) => new(value.Requests - start.Requests,
            value.EffectsRequests - start.EffectsRequests, value.WebSockets - start.WebSockets, value.Sent - start.Sent,
            value.Received - start.Received);
    }

    private sealed class TrafficWatch
    {
        private readonly ConcurrentDictionary<string, byte> _effectsPaths = new();
        private int _requests;
        private int _effectsRequests;
        private int _sockets;
        private int _sent;
        private int _received;

        public TrafficWatch(IPage page)
        {
            page.Request += (_, request) =>
            {
                Interlocked.Increment(ref _requests);
                var path = new Uri(request.Url).AbsolutePath;
                if (!path.Contains("/_content/Bzs.Blazor.Effects/", StringComparison.Ordinal)) return;
                _effectsPaths.TryAdd(path, 0);
                Interlocked.Increment(ref _effectsRequests);
            };
            page.WebSocket += (_, socket) =>
            {
                Interlocked.Increment(ref _sockets);
                socket.FrameSent += (_, _) => Interlocked.Increment(ref _sent);
                socket.FrameReceived += (_, _) => Interlocked.Increment(ref _received);
            };
        }

        public IEnumerable<string> EffectsPaths => _effectsPaths.Keys.Order(StringComparer.Ordinal);

        public Traffic Read() => new(Volatile.Read(ref _requests), Volatile.Read(ref _effectsRequests),
            Volatile.Read(ref _sockets), Volatile.Read(ref _sent), Volatile.Read(ref _received));
    }

    private sealed class GraphicsCostFactAttribute : FactAttribute
    {
        public GraphicsCostFactAttribute()
        {
            if (Environment.GetEnvironmentVariable("BZS_GRAPHICS_COST") != "1")
            {
                Skip = "Set BZS_GRAPHICS_COST=1 to collect local graphics measurements.";
            }
        }
    }
}
