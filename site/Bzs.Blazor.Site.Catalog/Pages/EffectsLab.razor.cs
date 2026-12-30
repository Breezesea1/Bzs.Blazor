using System.Globalization;
using Bzs.Blazor.Effects;
using Microsoft.AspNetCore.Components;

namespace Bzs.Blazor.Site.Client.Pages;

public sealed partial class EffectsLab
{
    private static readonly BzsEffectPreset Halo = new([new(BzsEffectKind.Halo)]);

    // The fluid scene draws in response to input. This editor compares backgrounds that run continuously.
    private static readonly BzsShaderBackground[] Backgrounds =
        Enum.GetValues<BzsShaderBackground>().Where(value => value != BzsShaderBackground.Fluid).ToArray();
    private static readonly BzsEffectStatusKind[] Statuses =
        Enum.GetValues<BzsEffectStatusKind>().Where(value => value != BzsEffectStatusKind.VoiceActivity).ToArray();

    private EffectsSettings _settings = new();
    private ElementReference _newLayerSelector;
    private BzsEffectKind? _newLayer;
    private int _sequence;
    private int _profileRevision;
    private bool _interactive;
    private string _configuration = "";
    private string _razor = "";
    private string? _importDraft;
    private string? _importError;
    private string? _importMessage;

    private string ImportDraft
    {
        get => _importDraft ?? _configuration;
        set => _importDraft = value;
    }

    private BzsMotion PreviewMotion => _settings.Running ? _settings.Motion : BzsMotion.Off;

    private string PresetName => _settings.Preset.Layers.SequenceEqual(Halo.Layers) ? "Halo"
        : _settings.Preset.Layers.SequenceEqual(BzsEffectPreset.HaloFade.Layers) ? "HaloFade" : "Custom";

    private IEnumerable<BzsEffectKind> AvailableLayers =>
        Enum.GetValues<BzsEffectKind>().Where(kind => !_settings.Preset.Layers.Any(layer => layer.Kind == kind));

    private BzsEffectKind? NextLayer => _newLayer is { } selected && AvailableLayers.Contains(selected)
        ? selected : AvailableLayers.Cast<BzsEffectKind?>().FirstOrDefault();

    protected override void OnInitialized() => RefreshExports();

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender)
        {
            _interactive = true;
            StateHasChanged();
        }
    }

    private void ToggleRunning() => Accept(_settings with { Running = !_settings.Running });

    private void Replay()
    {
        _sequence++;
        RestartMeasurement();
    }

    private void RestartMeasurement() => _profileRevision++;

    private void ChangePreset(ChangeEventArgs args)
    {
        var preset = (args.Value as string) switch
        {
            "Halo" => Halo,
            "HaloFade" => BzsEffectPreset.HaloFade,
            _ => _settings.Preset,
        };
        Accept(_settings with { Preset = preset });
    }

    private void SelectLayer(ChangeEventArgs args)
    {
        if (Enum.TryParse<BzsEffectKind>(args.Value as string, out var kind) && AvailableLayers.Contains(kind))
        {
            _newLayer = kind;
        }
    }

    private void AddLayer()
    {
        if (NextLayer is { } kind)
        {
            Accept(_settings with { Preset = new([.. _settings.Preset.Layers, new(kind)]) });
        }
    }

    private async Task RemoveLayer(BzsEffectKind kind)
    {
        Accept(_settings with { Preset = new(_settings.Preset.Layers.Where(layer => layer.Kind != kind).ToArray()) });
        await _newLayerSelector.FocusAsync(preventScroll: true);
    }

    private EffectsSettings WithLayer(BzsEffectLayer layer) =>
        _settings with { Preset = new(_settings.Preset.Layers.Select(existing => existing.Kind == layer.Kind ? layer : existing).ToArray()) };

    private void ChangeChoice<T>(ChangeEventArgs args, Func<T, EffectsSettings> change) where T : struct, Enum
    {
        if (Enum.TryParse<T>(args.Value as string, out var value) && Enum.IsDefined(value))
        {
            Accept(change(value));
        }
    }

    private void ChangeStrength(ChangeEventArgs args, Func<double, EffectsSettings> change)
    {
        if (double.TryParse(args.Value as string, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            && value is >= 0 and <= 1)
        {
            Accept(change(value));
        }
    }

    private void Accept(EffectsSettings settings)
    {
        _settings = settings;
        RefreshExports();
        RestartMeasurement();
    }

    private void RefreshExports()
    {
        _configuration = EffectsExport.Json(_settings);
        _razor = EffectsExport.Razor(_settings, DemoCulture.IsChinese(CultureInfo.CurrentUICulture.Name));
    }

    private void Import()
    {
        _importMessage = null;
        if (!EffectsExport.TryRead(ImportDraft, out var accepted, out var error))
        {
            _importError = error switch
            {
                EffectsExportError.Version => Text("请选择版本为 1 的场景配置。", "Choose a scene configuration with version 1."),
                EffectsExportError.Settings => Text("有不支持的设置。请检查选项名称、特效值及重复图层。",
                    "Some settings are unsupported. Check option names, effect values, and duplicate layer kinds."),
                _ => Text("无法读取 JSON。请检查语法和字段，或重新复制当前配置。",
                    "The JSON could not be read. Check its syntax and fields or copy the current settings again."),
            };
            return;
        }

        Accept(accepted!);
        ResetImportDraft();
        _importMessage = Text("已应用场景配置。", "Scene settings applied.");
    }

    private void ResetImportDraft()
    {
        _importDraft = null;
        _importError = null;
        _importMessage = null;
    }

    private static string Number(double value) => value.ToString(CultureInfo.InvariantCulture);

    private static string RangeStep(double value) =>
        Math.Abs(value * 20 - Math.Round(value * 20)) < 1e-10 ? "0.05" : "any";

    private static string Percent(double value) => value.ToString("P0", CultureInfo.CurrentUICulture);

    private static string Text(string zh, string en) =>
        DemoCulture.IsChinese(CultureInfo.CurrentUICulture.Name) ? zh : en;

    private static string Label<T>(T value) where T : struct, Enum => ((Enum)value) switch
    {
        BzsShaderBackground.Gradient => Text("渐变", "Gradient"),
        BzsShaderBackground.Aurora => Text("极光", "Aurora"),
        BzsShaderBackground.Beams => Text("光束", "Beams"),
        BzsShaderBackground.Waves => Text("波纹", "Waves"),
        BzsShaderBackground.Grid => Text("网格", "Grid"),
        BzsShaderBackground.Noise => Text("噪波", "Noise"),
        BzsThemeMode.System => Text("系统", "System"),
        BzsThemeMode.Light => Text("浅色", "Light"),
        BzsThemeMode.Dark => Text("深色", "Dark"),
        BzsEffectQuality.Low => Text("低", "Low"),
        BzsEffectQuality.Medium => Text("中", "Medium"),
        BzsEffectQuality.High => Text("高", "High"),
        BzsEffectTextTreatment.Reveal => Text("揭示", "Reveal"),
        BzsEffectTextTreatment.Disassemble => Text("拆散", "Disassemble"),
        BzsEffectTextTreatment.Type => Text("打字", "Type"),
        BzsEffectTextTreatment.Gradient => Text("渐变", "Gradient"),
        BzsEffectTextTreatment.Blur => Text("去模糊", "Blur"),
        BzsEffectTextTreatment.Roll => Text("滚动", "Roll"),
        BzsEffectStatusKind.Thinking => Text("思考中", "Thinking"),
        BzsEffectStatusKind.Loading => Text("加载中", "Loading"),
        BzsEffectStatusKind.Success => Text("成功", "Success"),
        BzsEffectStatusKind.Failure => Text("失败", "Failure"),
        BzsEffectKind.Halo => Text("光晕", "Halo"),
        BzsEffectKind.Fade => Text("渐入", "Fade"),
        BzsEffectKind.Slide => Text("滑入", "Slide"),
        BzsEffectKind.Scale => Text("缩放", "Scale"),
        BzsEffectKind.Spring => Text("弹入", "Spring"),
        BzsEffectKind.Stagger => Text("逐个入场", "Stagger"),
        BzsEffectKind.Morph => Text("边界变形", "Morph"),
        BzsEffectKind.TravelingBeam => Text("流动光束", "Traveling beam"),
        BzsEffectKind.LuminousEdge => Text("亮边", "Luminous edge"),
        BzsEffectKind.GradientStroke => Text("渐变描边", "Gradient stroke"),
        BzsEffectKind.Pulse => Text("脉冲", "Pulse"),
        BzsEffectKind.Spotlight => Text("聚光", "Spotlight"),
        BzsEffectKind.Attraction => Text("吸引", "Attraction"),
        BzsEffectKind.Trail => Text("轨迹", "Trail"),
        BzsEffectKind.Ripple => Text("点击波纹", "Ripple"),
        BzsEffectKind.FollowingLight => Text("跟随光", "Following light"),
        BzsEffectKind.Tilt => Text("倾斜", "Tilt"),
        _ => value.ToString()
    };
}

internal sealed record EffectsSettings
{
    public BzsShaderBackground Background { get; init; } = BzsShaderBackground.Aurora;
    public BzsEffectQuality Quality { get; init; } = BzsEffectQuality.Medium;
    public double Intensity { get; init; } = .7;
    public BzsThemeMode Mode { get; init; } = BzsThemeMode.Light;
    public BzsMotion Motion { get; init; } = BzsMotion.Smooth;
    public bool Running { get; init; } = true;
    public BzsEffectTextTreatment Text { get; init; } = BzsEffectTextTreatment.Reveal;
    public BzsEffectStatusKind Status { get; init; } = BzsEffectStatusKind.Success;
    public BzsEffectPreset Preset { get; init; } = BzsEffectPreset.HaloFade;
}
