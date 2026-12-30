using Bzs.Blazor.Site.Client.Pages;
using Bzs.Blazor.Effects;

namespace Bzs.Blazor.Tests;

public sealed class EffectsLabExportTests
{
    [Fact]
    public void ModifiedPresetAndCompositionRoundTripWithTheirOwnSettings()
    {
        var modified = new EffectsSettings
        {
            Background = BzsShaderBackground.Waves,
            Quality = BzsEffectQuality.High,
            Intensity = .45,
            Mode = BzsThemeMode.Dark,
            Motion = BzsMotion.Off,
            Text = BzsEffectTextTreatment.Type,
            Status = BzsEffectStatusKind.Loading,
            Preset = new([new(BzsEffectKind.Halo) { Strength = .35 }]),
        };
        var composition = modified with
        {
            Preset = new([.. modified.Preset.Layers, new(BzsEffectKind.Fade) { DurationMs = 520, DelayMs = 80 }])
        };

        foreach (var original in new[] { modified, composition })
        {
            var json = EffectsExport.Json(original);
            Assert.Contains("\"version\": 1", json);
            Assert.True(EffectsExport.TryRead(json, out var restored, out var error), error.ToString());
            Assert.NotNull(restored);
            Assert.Equal(BzsShaderBackground.Waves, restored.Background);
            Assert.Equal(BzsEffectQuality.High, restored.Quality);
            Assert.Equal(.45, restored.Intensity);
            Assert.Equal(BzsThemeMode.Dark, restored.Mode);
            Assert.Equal(BzsMotion.Off, restored.Motion);
            Assert.Equal(BzsEffectTextTreatment.Type, restored.Text);
            Assert.Equal(BzsEffectStatusKind.Loading, restored.Status);
            Assert.Equal(original.Preset.Layers.ToArray(), restored.Preset.Layers.ToArray());

            var razor = EffectsExport.Razor(restored);
            Assert.Contains("BzsShaderBackground.Waves", razor);
            Assert.Contains("BzsEffectQuality.High", razor);
            Assert.Contains("BzsMotion.Off", razor);
            Assert.Contains("Strength = 0.35", razor);
            if (original.Preset.Layers.Count > 1)
            {
                Assert.Contains("DurationMs = 520", razor);
                Assert.Contains("DelayMs = 80", razor);
            }
        }
    }

    [Theory]
    [InlineData("\"version\": 1", "\"version\": 2", "Version")]
    [InlineData("\"quality\": \"Medium\"", "\"quality\": \"Unknown\"", "Settings")]
    [InlineData("\"kind\": \"Fade\"", "\"kind\": \"Halo\"", "Settings")]
    [InlineData("\"intensity\": 0.7", "\"intensity\": 2", "Settings")]
    [InlineData("\"motion\": \"Smooth\"", "\"motion\": 0", "Document")]
    public void UnsupportedDocumentsCannotProduceAcceptedSettings(
        string original, string replacement, string expected)
    {
        var valid = EffectsExport.Json(new());
        var invalid = valid.Replace(original, replacement, StringComparison.Ordinal);
        Assert.NotEqual(valid, invalid);
        Assert.False(EffectsExport.TryRead(invalid, out var settings, out var error));
        Assert.Null(settings);
        Assert.Equal(expected, error.ToString());
    }
}
