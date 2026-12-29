using System.Text.Json;
using Bzs.Blazor.Demo.Client.Components;
using Bzs.Blazor.Effects;

namespace Bzs.Blazor.Tests;

public sealed class InteractiveEffectsExportTests
{
    [Fact]
    public void ExportCarriesTheEditedLayersMotionAndAcceptedDestination()
    {
        var settings = new InteractiveEffectsSettings
        {
            Entrance = BzsEffectKind.Slide,
            Edge = BzsEffectKind.LuminousEdge,
            Pointer = BzsEffectKind.Trail,
            Motion = BzsMotion.Off,
            Destination = "library",
            Duration = 680,
            VoiceLevel = 35,
            Attraction = false
        };

        using var json = JsonDocument.Parse(InteractiveEffectsExport.Json(settings));
        var root = json.RootElement;
        Assert.Equal(1, root.GetProperty("version").GetInt32());
        Assert.Equal("library", root.GetProperty("destination").GetString());
        Assert.Equal("Off", root.GetProperty("motion").GetString());
        Assert.False(root.GetProperty("attraction").GetBoolean());
        Assert.Equal(35, root.GetProperty("voiceLevel").GetInt32());
        var razor = InteractiveEffectsExport.Razor(settings);
        Assert.Contains("BzsEffectKind.Slide", razor);
        Assert.Contains("BzsEffectKind.LuminousEdge", razor);
        Assert.Contains("BzsEffectKind.Trail", razor);
        Assert.Contains("DurationMs = 680", razor);
        Assert.Contains("BzsMotion.Off", razor);
        Assert.Contains("BzsFluidMenu", razor);
        Assert.Contains("BzsEffectDock", razor);
        Assert.Contains("Library", razor);
    }
}
