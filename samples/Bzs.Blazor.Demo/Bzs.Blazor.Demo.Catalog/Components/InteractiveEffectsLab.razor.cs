using System.Globalization;
using Bzs.Blazor.Effects;

namespace Bzs.Blazor.Demo.Client.Components;

internal sealed record InteractiveEffectsSettings
{
    public BzsMotion Motion { get; init; } = BzsMotion.Smooth;
    public BzsEffectTextTreatment Text { get; init; } = BzsEffectTextTreatment.Reveal;
    public BzsEffectKind Entrance { get; init; } = BzsEffectKind.Fade;
    public BzsEffectKind Edge { get; init; } = BzsEffectKind.GradientStroke;
    public BzsEffectKind Pointer { get; init; } = BzsEffectKind.FollowingLight;
    public BzsPageTransitionKind Transition { get; init; } = BzsPageTransitionKind.Fade;
    public BzsEffectStatusKind Activity { get; init; } = BzsEffectStatusKind.Thinking;
    public int Duration { get; init; } = 500;
    public int VoiceLevel { get; init; } = 65;
    public bool Attraction { get; init; } = true;
    public string Destination { get; init; } = "studio";
}

public sealed partial class InteractiveEffectsLab
{
    private static readonly BzsEffectKind[] Entrances = [
        BzsEffectKind.Fade, BzsEffectKind.Slide, BzsEffectKind.Scale,
        BzsEffectKind.Spring, BzsEffectKind.Stagger, BzsEffectKind.Morph,
    ];
    private static readonly BzsEffectKind[] Edges = [
        BzsEffectKind.TravelingBeam, BzsEffectKind.LuminousEdge, BzsEffectKind.GradientStroke,
        BzsEffectKind.Pulse, BzsEffectKind.Spotlight,
    ];
    private static readonly BzsEffectKind[] Pointers = [
        BzsEffectKind.Attraction, BzsEffectKind.Trail, BzsEffectKind.Ripple,
        BzsEffectKind.FollowingLight, BzsEffectKind.Tilt,
    ];
    private static readonly string[] Destinations = ["studio", "archive", "library"];
    private static readonly IReadOnlyCollection<string> AttractedCommands = ["send"];
    private static readonly string[] Commands = ["send", "unavailable", "review"];

    private InteractiveEffectsSettings _settings = new();
    private int _sequence;
    private int _readings = 12;
    private bool _interactive;

    private static bool Chinese => DemoCulture.IsChinese(CultureInfo.CurrentUICulture.Name);
    private BzsEffectPreset Preset => new([
        new(_settings.Entrance) { DurationMs = _settings.Duration },
        new(_settings.Edge) { DurationMs = _settings.Duration, Strength = .65 },
        new(_settings.Pointer) { DurationMs = _settings.Duration, Strength = .8 },
    ]);
    private IReadOnlyList<double> Samples => [ .15, _settings.VoiceLevel / 100d, .3, _settings.VoiceLevel / 125d, .2 ];
    private IReadOnlyList<BzsDockAction> StationDestinations =>
        Destinations.Select(id => new BzsDockAction(id, DestinationName(id, Chinese), Disabled: id == "archive")).ToArray();
    private IReadOnlyList<BzsDockAction> StationCommands =>
        Commands.Select(id => new BzsDockAction(id, CommandName(id, Chinese), Disabled: id == "unavailable")).ToArray();

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender)
        {
            _interactive = true;
            StateHasChanged();
        }
    }

    private void Replay()
    {
        _sequence++;
        _readings++;
    }

    private void SelectDestination(string id) => _settings = _settings with { Destination = id };

    private void InvokeCommand(string id) => _settings = _settings with
    {
        Activity = id == "send" ? BzsEffectStatusKind.Success : BzsEffectStatusKind.Failure,
    };

    private static string Text(string zh, string en) => Local(Chinese, zh, en);

    internal static string Local(bool chinese, string zh, string en) => chinese ? zh : en;

    internal static string DestinationName(string id, bool chinese) => id switch
    {
        "library" => Local(chinese, "资料库", "Library"),
        "archive" => Local(chinese, "档案馆", "Archive"),
        _ => Local(chinese, "工作室", "Studio"),
    };

    internal static string CommandName(string id, bool chinese) => id switch
    {
        "send" => Local(chinese, "发送信号", "Send signal"),
        "review" => Local(chinese, "检查接收器", "Check receiver"),
        _ => Local(chinese, "校准设备", "Calibrate"),
    };

    internal static string ActivityText(BzsEffectStatusKind activity, bool chinese) => activity switch
    {
        BzsEffectStatusKind.Loading => Local(chinese, "正在加载信号记录。", "Loading signal records."),
        BzsEffectStatusKind.VoiceActivity => Local(chinese, "接收器检测到声音。", "The receiver detects voice activity."),
        BzsEffectStatusKind.Success => Local(chinese, "信号已发送。", "Signal sent."),
        BzsEffectStatusKind.Failure => Local(chinese, "接收器离线。", "The receiver is offline."),
        _ => Local(chinese, "正在准备信号。", "Preparing the signal."),
    };

    private static string Name(Enum value) => value switch
    {
        BzsMotion.Smooth => Text("流畅", "Smooth"),
        BzsMotion.Off => Text("关闭", "Off"),
        BzsEffectTextTreatment.Reveal => Text("逐字呈现", "Reveal"),
        BzsEffectTextTreatment.Disassemble => Text("拆散重组", "Disassemble"),
        BzsEffectTextTreatment.Type => Text("打字", "Type"),
        BzsEffectTextTreatment.Gradient => Text("渐变", "Gradient"),
        BzsEffectTextTreatment.Blur => Text("由模糊到清晰", "Blur"),
        BzsEffectTextTreatment.Roll => Text("数字滚动", "Roll"),
        BzsEffectKind.Fade => Text("淡入", "Fade"),
        BzsEffectKind.Slide => Text("滑入", "Slide"),
        BzsEffectKind.Scale => Text("缩放", "Scale"),
        BzsEffectKind.Spring => Text("弹入", "Spring"),
        BzsEffectKind.Stagger => Text("依次入场", "Stagger"),
        BzsEffectKind.Morph => Text("边界变形", "Morph"),
        BzsEffectKind.TravelingBeam => Text("流动光束", "Traveling beam"),
        BzsEffectKind.LuminousEdge => Text("亮边", "Luminous edge"),
        BzsEffectKind.GradientStroke => Text("渐变描边", "Gradient stroke"),
        BzsEffectKind.Pulse => Text("脉冲", "Pulse"),
        BzsEffectKind.Spotlight => Text("聚光", "Spotlight"),
        BzsEffectKind.Attraction => Text("吸引", "Attraction"),
        BzsEffectKind.Trail => Text("轨迹", "Trail"),
        BzsEffectKind.Ripple => Text("点击波纹", "Press ripple"),
        BzsEffectKind.FollowingLight => Text("跟随光", "Following light"),
        BzsEffectKind.Tilt => Text("倾斜", "Tilt"),
        BzsPageTransitionKind.Fade => Text("淡入", "Fade"),
        BzsPageTransitionKind.Ripple => Text("波纹", "Ripple"),
        BzsPageTransitionKind.Distortion => Text("扭曲", "Distortion"),
        BzsPageTransitionKind.Pixelation => Text("像素化", "Pixelation"),
        BzsPageTransitionKind.Shape => Text("形状", "Shape"),
        BzsEffectStatusKind.Thinking => Text("准备", "Thinking"),
        BzsEffectStatusKind.Loading => Text("加载", "Loading"),
        BzsEffectStatusKind.VoiceActivity => Text("语音", "Voice activity"),
        BzsEffectStatusKind.Success => Text("成功", "Success"),
        BzsEffectStatusKind.Failure => Text("失败", "Failure"),
        _ => throw new ArgumentOutOfRangeException(nameof(value)),
    };
}
