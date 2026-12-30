using System.Text.Encodings.Web;
using Bzs.Blazor.Effects;

namespace Bzs.Blazor.Site.Client.Components;

public sealed partial class GraphicsComparisonLab
{
    internal static string VerificationOpticalRazor() =>
        OpticalRazor(BzsThemeMode.Light, BzsMotion.Smooth, BzsEffectQuality.Medium, true, "Static scene");

    internal static string OpticalCss => """
        .bzs-graphics-comparison__stage {
            max-inline-size: 46rem;
            border-radius: var(--bzs-radius-container);
            color: var(--bzs-text);
            background: var(--bzs-surface-inset);
        }

        .bzs-graphics-comparison__scene {
            display: grid;
            isolation: isolate;
            min-inline-size: 0;
        }

        .bzs-graphics-comparison__scene > bzs-graphics-surface {
            display: flow-root;
            grid-area: 1 / 1;
            aspect-ratio: 16 / 9;
            min-block-size: 0;
            min-inline-size: 0;
            border-radius: var(--bzs-radius-container);
        }

        .bzs-graphics-comparison__scene > .bzs-graphics-comparison__source {
            pointer-events: none;
        }

        .bzs-graphics-comparison__scene > bzs-graphics-surface > [role="status"]:not(:empty) {
            margin: .5rem;
            padding: .4rem;
            color: var(--bzs-text);
            background: var(--bzs-surface);
            border-radius: var(--bzs-radius-control);
        }

        .bzs-graphics-comparison__fallback {
            margin: 0;
            padding: .75rem;
            background: repeating-linear-gradient(135deg, #10192b 0 12%, #223752 12% 24%);
            color: #fff;
        }
        """;

    private string RazorSource
    {
        get
        {
            var mode = _running && !_fallback ? BzsMotion.Smooth : BzsMotion.Off;
            var fallback = Text("静态场景", "Static scene");
            if (_scene == Scene.Optical)
                return OpticalRazor(_theme, mode, _quality, _sourceAvailable, fallback);

            var body = _scene switch
            {
                Scene.Particles => $$"""
                        <BzsParticleSurface Presentation="BzsParticlePresentation.Stars" Quality="BzsEffectQuality.{{_quality}}"
                                            BackgroundColor="{{BaseColor}}" Color="{{AccentColor}}">
                            <FallbackContent><p>{{fallback}}</p></FallbackContent>
                        </BzsParticleSurface>
                    """,
                Scene.Fluid => $$"""
                        <BzsShaderSurface Background="BzsShaderBackground.Fluid" Quality="BzsEffectQuality.{{_quality}}"
                                          Color="{{BaseColor}}" SecondaryColor="{{AccentColor}}">
                            <FallbackContent><p>{{fallback}}</p></FallbackContent>
                        </BzsShaderSurface>
                    """,
                _ => $$"""
                        <BzsGallery Items="Items" @bind-CurrentId="_currentId" Quality="BzsEffectQuality.{{_quality}}"
                                    AccessibleName="{{HtmlEncoder.Default.Encode(GalleryName)}}" />
                    """
            };
            var sample = $$"""
                @using Bzs.Blazor
                @using Bzs.Blazor.Effects

                <BzsThemeScope Mode="BzsThemeMode.{{_theme}}" Motion="BzsMotion.{{mode}}">
                {{body}}
                </BzsThemeScope>
                """;
            if (_scene != Scene.Gallery) return sample;

            var items = string.Join(Environment.NewLine, GalleryItems.Select(item => $"""        new("{item.Id}", "{item.Label}"),"""));
            return sample + $$"""


                @code {
                    private string? _currentId = "{{_currentId}}";
                    private static readonly BzsCarouselItem[] Items =
                    [
                {{items}}
                    ];
                }
                """;
        }
    }

    private static string OpticalRazor(
        BzsThemeMode theme, BzsMotion motion, BzsEffectQuality quality, bool sourceAvailable, string fallback)
    {
        var source = sourceAvailable ? $$"""
                        <BzsShaderSurface CanvasId="{{SourceId}}" Background="BzsShaderBackground.Waves"
                                          Quality="BzsEffectQuality.{{quality}}" Color="{{BaseColor}}" SecondaryColor="{{AccentColor}}"
                                          class="bzs-graphics-comparison__source" aria-hidden="true" />
            """ : "";
        return $$"""
            @using Bzs.Blazor
            @using Bzs.Blazor.Effects
            @using Microsoft.AspNetCore.Components.Web

            <HeadContent>
                <link rel="stylesheet" href="optical-stage.css" />
            </HeadContent>

            <BzsThemeScope Mode="BzsThemeMode.{{theme}}" Motion="BzsMotion.{{motion}}">
                <div class="bzs-graphics-comparison__stage">
                    <div class="bzs-graphics-comparison__scene">
            {{source}}
                        <BzsLensSurface SourceCanvasId="{{SourceId}}" Treatment="BzsLensTreatment.LiquidGlass"
                                        Quality="BzsEffectQuality.{{quality}}">
                            <FallbackContent><p class="bzs-graphics-comparison__fallback">{{fallback}}</p></FallbackContent>
                        </BzsLensSurface>
                    </div>
                </div>
            </BzsThemeScope>
            """;
    }
}
