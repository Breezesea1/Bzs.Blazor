using System.Globalization;
using Bzs.Blazor.Effects;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Bzs.Blazor.Site.Client.Components;

public sealed partial class GraphicsComparisonLab : IAsyncDisposable
{
    private const string SourceId = "bzs-graphics-comparison-source";
    private const string BaseColor = "#10192b";
    private const string AccentColor = "#91e8f3";

    private enum Scene { Optical, Particles, Fluid, Gallery }

    [Inject] private IJSRuntime JS { get; set; } = default!;

    private Task<IJSObjectReference>? _module;
    private bool _disposed;
    private bool _interactive;
    private bool _measurementUnavailable;
    private bool _running;
    private bool _fallback;
    private bool _sourceAvailable = true;
    private Scene _scene = Scene.Optical;
    private BzsEffectQuality _quality = BzsEffectQuality.Medium;
    private BzsThemeMode _theme = BzsThemeMode.Light;
    private int _revision;
    private int _instance;
    private string _currentId = "harbor";

    private string GalleryName => Text("信号画廊", "Signal gallery");
    private IReadOnlyList<BzsCarouselItem> GalleryItems =>
    [
        new("harbor", Text("港湾", "Harbor")),
        new("beacon", Text("信标", "Beacon")),
        new("orbit", Text("轨道", "Orbit"))
    ];

    private string SceneHint => _scene switch
    {
        Scene.Optical => Text("液态玻璃折射共享波纹画布。关闭共享画布可查看光学源丢失时的替代展示。",
            "Liquid glass refracts a shared waves canvas. Withdraw the shared canvas to see what happens when the optical source disappears."),
        Scene.Particles => Text("星场在前景保持可用时运行。画质影响粒子预算和缓冲区尺寸。",
            "The star field runs behind usable foreground content. Quality affects the particle budget and buffer size."),
        Scene.Fluid => Text("移动指针或在触屏上拖动以扰动流体。静止一段时间后，模拟停止更新。",
            "Move the pointer or drag on touch to disturb the fluid. The simulation settles and stops drawing after input ends."),
        _ => Text("按左右方向键、Home 或 End，或用触屏滑动。图形不可用时仍可浏览当前项目。",
            "Use Left or Right, Home or End, or swipe on touch. The current item remains browsable when graphics are unavailable.")
    };

    private RenderFragment Fallback => builder =>
    {
        builder.OpenElement(0, "p");
        builder.AddAttribute(1, "class", "bzs-graphics-comparison__fallback");
        builder.AddContent(2, Text("静态场景", "Static scene"));
        builder.CloseElement();
    };

    private string SourceLink => "_content/Bzs.Blazor.Effects/Components/" + (_scene switch
    {
        Scene.Optical => "Lens/BzsLensSurface.razor.js",
        Scene.Particles => "Particles/BzsParticleSurface.razor.js",
        Scene.Fluid => "Graphics/BzsShaderSurface.razor.js",
        _ => "Gallery/BzsGallery.razor.js",
    });

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;

        try
        {
            _module = JS.InvokeAsync<IJSObjectReference>("import",
                "./_content/Bzs.Blazor.Site.Catalog/Components/GraphicsComparisonLab.razor.js").AsTask();
            await _module;
        }
        catch (Exception error) when (error is JSDisconnectedException or JSException or OperationCanceledException)
        {
            _measurementUnavailable = true;
        }

        _interactive = true;
        if (!_disposed) StateHasChanged();
    }

    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        if (_module is null) return;

        try
        {
            await (await _module).DisposeAsync();
        }
        catch (Exception error) when (error is JSDisconnectedException or JSException or OperationCanceledException)
        {
            // The browser may have left while the measurement module was loading.
        }
    }

    private void RestartSample() => _revision++;

    private void ToggleRunning()
    {
        _running = !_running;
        _fallback = false;
        RestartSample();
    }

    private void ToggleFallback()
    {
        _fallback = !_fallback;
        RestartSample();
    }

    private void Retry()
    {
        _instance++;
        RestartSample();
    }

    private void SelectItem(string id)
    {
        _currentId = id;
        RestartSample();
    }

    private static string SceneName(Scene scene) => scene switch
    {
        Scene.Optical => Text("液态玻璃", "Liquid glass"),
        Scene.Particles => Text("星场粒子", "Star field"),
        Scene.Fluid => Text("交互流体", "Interactive fluid"),
        _ => Text("三维画廊", "3D gallery")
    };

    private static string QualityName(BzsEffectQuality quality) => quality switch
    {
        BzsEffectQuality.Low => Text("低", "Low"),
        BzsEffectQuality.High => Text("高", "High"),
        _ => Text("中", "Medium")
    };

    private static string Text(string zh, string en) => DemoCulture.IsChinese(CultureInfo.CurrentUICulture.Name) ? zh : en;
}
