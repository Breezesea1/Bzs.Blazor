using System.Text.Json;
using Bzs.Blazor.Demo.Client.Components;
using System.Text.Json.Serialization;
using System.Text.Json.Nodes;

namespace Bzs.Blazor.Demo.Client.Pages;

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = true,
    WriteIndented = true,
    GenerationMode = JsonSourceGenerationMode.Metadata)]
[JsonSerializable(typeof(MaterialSettings))]
internal sealed partial class MaterialJsonContext : JsonSerializerContext;

internal static class MaterialExport
{
    private static readonly MaterialJsonContext Context = new(new JsonSerializerOptions(MaterialJsonContext.Default.Options)
    {
        RespectNullableAnnotations = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false,
        MaxDepth = 8,
    });

    public static string Json(MaterialSettings value) => JsonSerializer.Serialize(value, Context.MaterialSettings);

    public static MaterialSettings Import(string json)
    {
        if (string.IsNullOrWhiteSpace(json) || json.Length > 16384)
        {
            throw new FormatException("Expected a theme document of at most 16384 characters.");
        }

        try
        {
            var parsed = JsonNode.Parse(json, documentOptions: new JsonDocumentOptions
            {
                MaxDepth = 8,
                AllowDuplicateProperties = false,
            });
            if (parsed is not JsonObject document || !document.ContainsKey("version"))
            {
                throw new FormatException("Expected a versioned theme object.");
            }

            // Source-generated deserialization of init-only records passes
            // zeroes for omitted members. Fill omissions from the v1 profile
            // before deserializing and leave explicit nulls for validation.
            var defaults = JsonSerializer.SerializeToNode(new MaterialSettings(), Context.MaterialSettings)!.AsObject();
            AddDefaults(document, defaults);
            if (document["glass"] is JsonObject glass)
            {
                AddDefaults(glass, defaults["glass"]!.AsObject());
            }
            var value = document.Deserialize(Context.MaterialSettings);
            if (value is not { Version: 1, Glass: not null, CornerRadius: >= 0 and <= 32, BodySize: >= 12 and <= 22 }
                || !Enum.IsDefined(value.Density) || !Enum.IsDefined(value.Mode) || !Enum.IsDefined(value.Material)
                || !Enum.IsDefined(value.Quality) || !Enum.IsDefined(value.Motion))
            {
                throw new FormatException("Unknown version or invalid theme settings.");
            }

            // The same validator guards runtime styles, the external stylesheet
            // and every imported profile before the caller accepts any change.
            _ = Css(value);
            return value;
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException or ArgumentException)
        {
            throw new FormatException("Invalid theme profile.", error);
        }
    }

    private static void AddDefaults(JsonObject target, JsonObject defaults)
    {
        foreach (var item in defaults)
        {
            if (!target.ContainsKey(item.Key))
            {
                target.Add(item.Key, item.Value?.DeepClone());
            }
        }
    }

    public static string Css(MaterialSettings settings) => settings.ToTheme().ToStyleSheet("project-theme");

    public static string CSharp(MaterialSettings settings)
    {
        var theme = settings.ToTheme();
        var glass = theme.Glass;
        return $$"""
            using Bzs.Blazor;

            public static class ProjectTheme
            {
                public static BzsTheme Value { get; } = BzsThemes.Default with
                {
                    LightColors = BzsThemes.Light with { Primary = "{{theme.LightColors.Primary}}", OnPrimary = "{{theme.LightColors.OnPrimary}}" },
                    DarkColors = BzsThemes.Dark with { Primary = "{{theme.DarkColors.Primary}}", OnPrimary = "{{theme.DarkColors.OnPrimary}}" },
                    Shape = BzsThemes.Default.Shape with { ControlRadius = "{{theme.Shape.ControlRadius}}" },
                    Typography = BzsThemes.Default.Typography with { FontSize = "{{theme.Typography.FontSize}}" },
                    SpacingUnit = {{theme.SpacingUnit}},
                    Glass = new BzsGlassSettings
                    {
                        Opacity = {{glass.Opacity}}, Blur = {{glass.Blur}}, Saturation = {{glass.Saturation}},
                        Radius = {{glass.Radius}}, Intensity = {{glass.Intensity}}, Refraction = {{glass.Refraction}},
                    },
                };
            }
            """;
    }

    public static string Razor(MaterialSettings settings, bool external)
    {
        var appearance = external ? "Class=\"project-theme\"" : "Theme=\"ProjectTheme.Value\" CspNonce=\"@StyleNonce\"";
        var nonce = external ? string.Empty : """
                [Parameter, EditorRequired] public string StyleNonce { get; set; } = default!;
            """;
        var source = settings.Detailed
            ? $$"""    private static readonly BzsOpticalSource Background = BzsOpticalSource.Image("{{(settings.Ribbon ? GlassRibbon.Url : OpticalPattern.Url)}}");"""
            : string.Empty;
        var open = settings.Detailed ? "<BzsOpticalBackground Source=\"@Background\">" : string.Empty;
        var close = settings.Detailed ? "</BzsOpticalBackground>" : string.Empty;
        return $$"""
            @using Bzs.Blazor

            <BzsThemeProvider {{appearance}}
                              Mode="BzsThemeMode.{{settings.Mode}}" Density="BzsDensity.{{settings.Density}}"
                              Motion="BzsMotion.{{settings.Motion}}" GlassQuality="BzsGlassQuality.{{settings.Quality}}"
                              Material="BzsMaterial.{{settings.Material}}">
                {{open}}
                <BzsSurface Level="BzsSurfaceLevel.Modal" role="region" aria-label="Project draft">
                    <BzsTextInput Label="Project name" @bind-Value="_name" />
                    <BzsButton Click="Save">Save draft</BzsButton>
                    <BzsThemeScope Material="BzsMaterial.Solid">
                        <BzsButton Material="BzsMaterial.Glass" Variant="BzsButtonVariant.Secondary" Color="BzsColor.Primary" Click="Restore">Restore</BzsButton>
                    </BzsThemeScope>
                </BzsSurface>
                {{close}}
            </BzsThemeProvider>

            @code {
            {{nonce}}
            {{source}}
                private string? _name = "Orion";
                private string? _saved = "Orion";
                private void Save() => _saved = _name;
                private void Restore() => _name = _saved;
            }
            """;
    }
}
