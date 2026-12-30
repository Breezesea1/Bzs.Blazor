using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Bzs.Blazor.Effects;

namespace Bzs.Blazor.Site.Client.Pages;

internal static class EffectsExport
{
    private const int FormatVersion = 1;
    private const int MaximumDocumentLength = 16_384;

    internal static string Json(EffectsSettings scene) => JsonSerializer.Serialize(
        new EffectsExportDocument(FormatVersion, scene.Background.ToString(), scene.Quality.ToString(),
            scene.Intensity, scene.Mode.ToString(), scene.Motion.ToString(), scene.Running, scene.Text.ToString(),
            scene.Status.ToString(), scene.Preset.Layers.Select(layer => new EffectsExportLayer(layer.Kind.ToString(),
                layer.Enabled, layer.Strength, layer.DurationMs, layer.DelayMs, layer.StaggerMs)).ToArray()),
        EffectsExportJsonContext.Default.EffectsExportDocument);

    internal static bool TryRead(string json, out EffectsSettings? accepted, out EffectsExportError error)
    {
        accepted = null;
        error = EffectsExportError.Document;
        if (json.Length > MaximumDocumentLength) return false;

        EffectsExportDocument? document;
        try
        {
            using var parsed = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 8 });
            if (parsed.RootElement.ValueKind != JsonValueKind.Object) return false;
            if (!parsed.RootElement.TryGetProperty("version", out var version)
                || version.ValueKind != JsonValueKind.Number
                || !version.TryGetInt32(out var versionNumber)
                || versionNumber != FormatVersion)
            {
                error = EffectsExportError.Version;
                return false;
            }

            document = JsonSerializer.Deserialize(json, EffectsExportJsonContext.Default.EffectsExportDocument);
        }
        catch (JsonException)
        {
            return false;
        }

        error = EffectsExportError.Settings;
        if (document is null || document.Layers is null || document.Layers.Length > Enum.GetValues<BzsEffectKind>().Length
            || !TryChoice<BzsShaderBackground>(document.Background, out var background) || background == BzsShaderBackground.Fluid
            || !TryChoice<BzsEffectQuality>(document.Quality, out var quality)
            || !TryChoice<BzsThemeMode>(document.Mode, out var mode)
            || !TryChoice<BzsMotion>(document.Motion, out var motion) || motion == BzsMotion.Spring
            || !TryChoice<BzsEffectTextTreatment>(document.Text, out var text)
            || !TryChoice<BzsEffectStatusKind>(document.Status, out var status) || status == BzsEffectStatusKind.VoiceActivity
            || !ValidStrength(document.Intensity))
        {
            return false;
        }

        var layers = new List<BzsEffectLayer>(document.Layers.Length);
        var kinds = new HashSet<BzsEffectKind>();
        foreach (var layer in document.Layers)
        {
            if (layer is null || !TryChoice<BzsEffectKind>(layer.Kind, out var kind) || !kinds.Add(kind)
                || !ValidStrength(layer.Strength) || layer.DurationMs is < 0 or > 60_000
                || layer.DelayMs is < 0 or > 60_000 || layer.StaggerMs is < 0 or > 60_000)
            {
                return false;
            }

            layers.Add(new(kind)
            {
                Enabled = layer.Enabled,
                Strength = layer.Strength,
                DurationMs = layer.DurationMs,
                DelayMs = layer.DelayMs,
                StaggerMs = layer.StaggerMs
            });
        }

        accepted = new EffectsSettings
        {
            Background = background,
            Quality = quality,
            Mode = mode,
            Motion = motion,
            Running = document.Running,
            Intensity = document.Intensity,
            Text = text,
            Status = status,
            Preset = new(layers.AsReadOnly()),
        };
        error = EffectsExportError.None;
        return true;
    }

    internal static string Razor(EffectsSettings scene, bool chinese = false)
    {
        var motion = scene.Running ? scene.Motion : BzsMotion.Off;
        var layers = string.Concat(scene.Preset.Layers.Select(layer => FormattableString.Invariant(
            $$"""
                    new(BzsEffectKind.{{layer.Kind}})
                    {
                        Enabled = {{(layer.Enabled ? "true" : "false")}},
                        Strength = {{layer.Strength:R}},
                        DurationMs = {{layer.DurationMs}},
                        DelayMs = {{layer.DelayMs}},
                        StaggerMs = {{layer.StaggerMs}}
                    },

            """)));
        var title = chinese ? "信号工作室" : "Signal studio";
        var description = chinese ? "为下一次传输调试场景。" : "Tune the scene for the next transmission.";
        var fallback = chinese ? "静态背景" : "Static background";
        return $$"""
            @using Bzs.Blazor
            @using Bzs.Blazor.Effects

            <BzsThemeScope Mode="BzsThemeMode.{{scene.Mode}}" Motion="BzsMotion.{{motion}}">
                <BzsShaderSurface CanvasId="effects-export-canvas" Background="BzsShaderBackground.{{scene.Background}}"
                                  Quality="BzsEffectQuality.{{scene.Quality}}" Intensity="{{scene.Intensity.ToString("R", CultureInfo.InvariantCulture)}}">
                    <FallbackContent>
                        <BzsContainer>
                            <p>{{fallback}}</p>
                        </BzsContainer>
                    </FallbackContent>
                    <ChildContent>
                        <BzsContainer>
                            <BzsEffect Preset="@Preset">
                                <BzsSurface Level="BzsSurfaceLevel.Elevated" Material="BzsMaterial.Solid">
                                    <BzsContainer>
                                        <h3 data-bzs-effect-item><BzsEffectText Text="{{title}}" Treatment="BzsEffectTextTreatment.{{scene.Text}}" /></h3>
                                        <p data-bzs-effect-item>{{description}}</p>
                                        <BzsEffectStatus State="BzsEffectStatusKind.{{scene.Status}}" />
                                    </BzsContainer>
                                </BzsSurface>
                            </BzsEffect>
                        </BzsContainer>
                    </ChildContent>
                </BzsShaderSurface>
            </BzsThemeScope>

            @code {
                private static readonly BzsEffectPreset Preset = new(new BzsEffectLayer[]
                {
            {{layers}}    });
            }
            """;
    }

    internal static string VerificationRazor() => Razor(VerificationSettings());

    internal static string VerificationJson() => Json(VerificationSettings());

    private static EffectsSettings VerificationSettings() => new()
    {
        Background = BzsShaderBackground.Waves,
        Quality = BzsEffectQuality.High,
        Mode = BzsThemeMode.Dark,
        Intensity = .45,
        Text = BzsEffectTextTreatment.Type,
        Status = BzsEffectStatusKind.Thinking,
        Preset = new([
            new(BzsEffectKind.Halo) { Strength = .35 },
            new(BzsEffectKind.Fade) { DurationMs = 520, DelayMs = 80 },
            new(BzsEffectKind.LuminousEdge) { Strength = .6 },
        ])
    };

    private static bool TryChoice<T>(string? input, out T value) where T : struct, Enum =>
        Enum.TryParse(input, out value) && Enum.GetName(value) == input;

    private static bool ValidStrength(double value) => value is >= 0 and <= 1;
}

internal enum EffectsExportError
{
    None,
    Version,
    Document,
    Settings,
}

internal sealed record EffectsExportDocument(int Version, string Background, string Quality, double Intensity,
    string Mode, string Motion, bool Running, string Text, string Status, EffectsExportLayer[] Layers);

internal sealed record EffectsExportLayer(string Kind, bool Enabled, double Strength, int DurationMs, int DelayMs, int StaggerMs);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, WriteIndented = true,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, RespectRequiredConstructorParameters = true,
    AllowDuplicateProperties = false)]
[JsonSerializable(typeof(EffectsExportDocument))]
internal sealed partial class EffectsExportJsonContext : JsonSerializerContext;
