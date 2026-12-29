using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Bzs.Blazor.Effects;

namespace Bzs.Blazor.Demo.Client.Components;

internal static class InteractiveEffectsExport
{
    internal static string Json(InteractiveEffectsSettings settings, int readings = 12, bool chinese = false) =>
        JsonSerializer.Serialize(new InteractiveEffectsDocument(1, chinese ? "zh-Hans" : "en-US",
            settings.Motion.ToString(), settings.Text.ToString(), settings.Entrance.ToString(), settings.Edge.ToString(),
            settings.Pointer.ToString(), settings.Transition.ToString(), settings.Activity.ToString(), settings.Duration,
            settings.VoiceLevel, settings.Attraction, settings.Destination, readings),
            InteractiveEffectsJsonContext.Default.InteractiveEffectsDocument);

    internal static string Razor(InteractiveEffectsSettings settings, bool chinese = false, int readings = 12)
    {
        var attraction = settings.Attraction ? "true" : "false";
        var text = settings.Text == BzsEffectTextTreatment.Roll
            ? $$"""
              <span>{{Local("信号读数", "Signal readings")}} </span>
              <BzsEffectText Treatment="BzsEffectTextTreatment.Roll" Value="@_readings" DurationMs="{{settings.Duration}}" />
              """
            : $$"""
              <BzsEffectText @key="_sequence" Treatment="BzsEffectTextTreatment.{{settings.Text}}" DurationMs="{{settings.Duration}}"
                             Text="{{Local("信号台已就绪。", "The signal console is ready.")}}" />
              """;
        var replay = settings.Text == BzsEffectTextTreatment.Roll ? "_sequence++; _readings++;" : "_sequence++;";
        var readingsField = settings.Text == BzsEffectTextTreatment.Roll ? $"    private int _readings = {readings};\n" : "";
        var sample = (settings.VoiceLevel / 100d).ToString("R", CultureInfo.InvariantCulture);
        var quietSample = (settings.VoiceLevel / 125d).ToString("R", CultureInfo.InvariantCulture);

        return $$"""
            @using Bzs.Blazor
            @using Bzs.Blazor.Effects
            @using Microsoft.AspNetCore.Components.Web

            <BzsThemeScope Motion="BzsMotion.{{settings.Motion}}">
                <BzsPillNavigation AccessibleName="{{Local("信号场景", "Signal stations")}}" Destinations="@Stations"
                                   Current="@_destination" CurrentChanged="SelectStation" />
                <BzsFluidMenu Label="{{Local("切换场景", "Switch station")}}" Destinations="@Stations"
                              Current="@_destination" CurrentChanged="SelectStation" />
                <BzsPageTransition Destination="@_destination" Kind="BzsPageTransitionKind.{{settings.Transition}}" DurationMs="{{settings.Duration}}">
                    <BzsEffect Preset="@Layers" Sequence="@_sequence">
                        <BzsEffectCard Title="@StationName" Attraction="{{attraction}}">
                            <ChildContent>
                                <p data-bzs-effect-item>
                                    {{text.Replace("\n", "\n                        ", StringComparison.Ordinal)}}
                                </p>
                                <div data-bzs-effect-item>
                                    <BzsEffectStatus State="@_activity" Samples="@Samples" Text="@ActivityText" />
                                </div>
                            </ChildContent>
                        </BzsEffectCard>
                    </BzsEffect>
                </BzsPageTransition>
                <div>
                    <BzsButton Variant="BzsButtonVariant.Secondary" Click="Replay">{{Local("重播预览", "Replay preview")}}</BzsButton>
                </div>
                <BzsEffectDock AccessibleName="{{Local("信号命令", "Signal commands")}}" Actions="@Commands"
                               ActionInvoked="InvokeCommand" Attraction="{{attraction}}" AttractedActionIds="@AttractedCommands" />
            </BzsThemeScope>

            @code {
                private static readonly BzsEffectPreset Layers = new(new BzsEffectLayer[]
                {
                    new(BzsEffectKind.{{settings.Entrance}}) { DurationMs = {{settings.Duration}} },
                    new(BzsEffectKind.{{settings.Edge}}) { DurationMs = {{settings.Duration}}, Strength = .65 },
                    new(BzsEffectKind.{{settings.Pointer}}) { DurationMs = {{settings.Duration}}, Strength = .8 },
                });

                private static readonly string[] AttractedCommands = ["send"];

                private static readonly double[] Samples = [.15, {{sample}}, .3, {{quietSample}}, .2];

                private static readonly BzsDockAction[] Stations =
                [
                    new("studio", {{Quote(InteractiveEffectsLab.DestinationName("studio", chinese))}}),
                    new("archive", {{Quote(InteractiveEffectsLab.DestinationName("archive", chinese))}}, Disabled: true),
                    new("library", {{Quote(InteractiveEffectsLab.DestinationName("library", chinese))}}),
                ];

                private static readonly BzsDockAction[] Commands =
                [
                    new("send", {{Quote(InteractiveEffectsLab.CommandName("send", chinese))}}),
                    new("unavailable", {{Quote(InteractiveEffectsLab.CommandName("unavailable", chinese))}}, Disabled: true),
                    new("review", {{Quote(InteractiveEffectsLab.CommandName("review", chinese))}}),
                ];

                private string _destination = {{Quote(settings.Destination)}};
                private BzsEffectStatusKind _activity = BzsEffectStatusKind.{{settings.Activity}};
                private int _sequence;
            {{readingsField}}
                private string StationName => Stations.First(station => station.Id == _destination).Label;
                private string ActivityText => _activity switch
                {
                    BzsEffectStatusKind.Loading => {{Status(BzsEffectStatusKind.Loading)}},
                    BzsEffectStatusKind.VoiceActivity => {{Status(BzsEffectStatusKind.VoiceActivity)}},
                    BzsEffectStatusKind.Success => {{Status(BzsEffectStatusKind.Success)}},
                    BzsEffectStatusKind.Failure => {{Status(BzsEffectStatusKind.Failure)}},
                    _ => {{Status(BzsEffectStatusKind.Thinking)}},
                };

                private void Replay() { {{replay}} }
                private void SelectStation(string id) => _destination = id;
                private void InvokeCommand(string id) =>
                    _activity = id == "send" ? BzsEffectStatusKind.Success : BzsEffectStatusKind.Failure;
            }
            """;

        string Local(string zh, string en) => InteractiveEffectsLab.Local(chinese, zh, en);
        string Status(BzsEffectStatusKind state) => Quote(InteractiveEffectsLab.ActivityText(state, chinese));
    }

    internal static string VerificationRazor() => Razor(VerificationSettings);

    internal static string VerificationJson() => Json(VerificationSettings);

    private static InteractiveEffectsSettings VerificationSettings => new()
    {
        Text = BzsEffectTextTreatment.Roll,
        Entrance = BzsEffectKind.Slide,
        Edge = BzsEffectKind.LuminousEdge,
        Pointer = BzsEffectKind.Trail,
        Transition = BzsPageTransitionKind.Shape,
        Activity = BzsEffectStatusKind.VoiceActivity,
        Destination = "library",
        Duration = 680,
        VoiceLevel = 35,
    };

    private static string Quote(string value) =>
        "\"" + JsonEncodedText.Encode(value, JavaScriptEncoder.UnsafeRelaxedJsonEscaping) + "\"";
}

internal sealed record InteractiveEffectsDocument(int Version, string Culture, string Motion, string TextTreatment,
    string Entrance, string Edge, string Pointer, string Transition, string Activity, int DurationMs, int VoiceLevel,
    bool Attraction, string Destination, int Readings);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, WriteIndented = true)]
[JsonSerializable(typeof(InteractiveEffectsDocument))]
internal sealed partial class InteractiveEffectsJsonContext : JsonSerializerContext;
