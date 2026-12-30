using System.Globalization;
using Bzs.Blazor;
using Bzs.Blazor.Site.Client;
using Bzs.Blazor.Site.Client.Pages;
using Bzs.Blazor.Site.Client.Components;

if (args.Length is < 1 or > 2 || (args.Length == 2 && args[1] != "--effects"))
{
    throw new ArgumentException("Supply the temporary consumer directory and optionally --effects.");
}

var root = Path.GetFullPath(args[0]);
var host = Path.Combine(root, "Bzs.Blazor.Consumer");
var client = Path.Combine(root, "Bzs.Blazor.Consumer.Client");
if (!File.Exists(Path.Combine(host, "Bzs.Blazor.Consumer.csproj")) ||
    !File.Exists(Path.Combine(client, "Bzs.Blazor.Consumer.Client.csproj")))
{
    throw new DirectoryNotFoundException("A package-only consumer is required.");
}

// Exercise the same import/export boundary exposed to the visitor. Only
// generated source and CSS cross into the app built from the local packages.
var settings = MaterialExport.Import("""
    {
      "version": 1,
      "lightBrand": "#21528E",
      "darkBrand": "#DED1FF",
      "spacing": 6,
      "bodySize": 16,
      "cornerRadius": 14,
      "motion": "Off",
      "density": "Comfortable",
      "quality": "Optical",
      "detailed": true,
      "glass": { "opacity": 86, "blur": 12, "refraction": 20 }
    }
    """);

if (MaterialExport.Import(MaterialExport.Json(settings)) != settings)
    throw new InvalidOperationException("The material export failed its JSON round trip.");

var components = Path.Combine(client, "Components");
File.WriteAllText(Path.Combine(components, "ExportTaskNotifications.razor"), TaskNotifications.ExampleSource);
var webRoot = Path.Combine(host, "wwwroot");
var withEffects = args.Length == 2;
var references = Path.Combine(host, "Components", "References");
Directory.CreateDirectory(references);
var uiCulture = CultureInfo.CurrentUICulture;
try
{
    foreach (var entry in ReferenceDirectory.All.Where(entry => entry.RequiresEffects == withEffects))
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-Hans");
        File.WriteAllText(Path.Combine(references, entry.ComponentName + "Light.razor"),
            entry.Snippet(false, BzsThemeMode.Light, BzsMaterial.Glass));
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        File.WriteAllText(Path.Combine(references, entry.ComponentName + "Dark.razor"),
            entry.Snippet(true, BzsThemeMode.Dark, BzsMaterial.Solid));
    }
}
finally
{
    CultureInfo.CurrentUICulture = uiCulture;
}

if (withEffects)
{
    var json = EffectsExport.VerificationJson();
    if (!EffectsExport.TryRead(json, out var scene, out _) || scene is null ||
        EffectsExport.Razor(scene) != EffectsExport.VerificationRazor())
        throw new InvalidOperationException("The effects export failed its JSON round trip.");

    var settingsDirectory = Path.Combine(webRoot, "exports");
    Directory.CreateDirectory(settingsDirectory);
    File.WriteAllText(Path.Combine(settingsDirectory, "effects.json"), json);
    File.WriteAllText(Path.Combine(settingsDirectory, "interactive.json"), InteractiveEffectsExport.VerificationJson());
    File.WriteAllText(Path.Combine(components, "ExportEffects.razor"), EffectsExport.VerificationRazor());
    File.WriteAllText(Path.Combine(components, "ExportInteractive.razor"), InteractiveEffectsExport.VerificationRazor());
    File.WriteAllText(Path.Combine(components, "ExportOptical.razor"), GraphicsComparisonLab.VerificationOpticalRazor());
    File.WriteAllText(Path.Combine(webRoot, "optical-stage.css"), GraphicsComparisonLab.OpticalCss);
    File.WriteAllText(Path.Combine(host, "Components", "Pages", "OpticalExport.razor"), """
        @page "/exports/optical"
        @rendermode InteractiveServer

        <PageTitle>Optical export</PageTitle>
        <h1>Optical export</h1>
        <ExportOptical />
        <ExportReady />
        """);
    File.WriteAllText(Path.Combine(host, "Components", "Pages", "EffectExport.razor"), """
        @page "/exports/effects"
        @rendermode InteractiveServer

        <PageTitle>Effects export</PageTitle>
        <h1>Effects export</h1>
        <ExportEffects />
        <ExportReady />
        """);
    File.WriteAllText(Path.Combine(host, "Components", "Pages", "InteractiveExport.razor"), """
        @page "/exports/interactive"
        @rendermode InteractiveServer

        <PageTitle>Interactive export</PageTitle>
        <h1>Interactive export</h1>
        <ExportInteractive />
        <ExportReady />
        """);
    File.WriteAllText(Path.Combine(host, "Components", "Pages", "GalleryExport.razor"), """
        @page "/exports/gallery"
        @using Bzs.Blazor.Consumer.Components.References
        @rendermode InteractiveServer

        <PageTitle>Gallery reference</PageTitle>
        <h1>Gallery reference</h1>
        <BzsGalleryLight />
        <ExportReady />
        """);
}

Directory.CreateDirectory(webRoot);
File.WriteAllText(Path.Combine(components, "ProjectTheme.cs"), MaterialExport.CSharp(settings));
File.WriteAllText(Path.Combine(webRoot, "project-theme.css"), MaterialExport.Css(settings));
foreach (var mode in new[] { BzsThemeMode.Light, BzsThemeMode.Dark })
{
    var calibration = settings with { Mode = mode };
    var ribbon = calibration with { Ribbon = true };
    File.WriteAllText(Path.Combine(components, $"ExportTyped{mode}.razor"), MaterialExport.Razor(calibration, external: false));
    File.WriteAllText(Path.Combine(components, $"ExportExternal{mode}.razor"), MaterialExport.Razor(calibration, external: true));
    File.WriteAllText(Path.Combine(components, $"ExportTyped{mode}Ribbon.razor"), MaterialExport.Razor(ribbon, external: false));
    File.WriteAllText(Path.Combine(components, $"ExportExternal{mode}Ribbon.razor"), MaterialExport.Razor(ribbon, external: true));
}

File.WriteAllText(Path.Combine(components, "ExportReady.razor"), """
    @if (_ready)
    {
        <span role="status">Exports interactive</span>
    }
    @code {
        private bool _ready;
        protected override void OnAfterRender(bool firstRender)
        {
            if (!firstRender) return;
            _ready = true;
            StateHasChanged();
        }
    }
    """);

File.WriteAllText(Path.Combine(components, "ExportThemeScopes.razor"), """
    <button type="button" @onclick="InheritMode">Inherit parent mode</button>
    <button type="button" @onclick="DarkenParent">Set parent to dark</button>
    <BzsThemeProvider Theme="@(External ? BzsThemes.Default : ProjectTheme.Value)"
                      Class="@(External ? "project-theme export-frame" : null)" CspNonce="@StyleNonce"
                      Mode="@_parentMode" Material="BzsMaterial.Solid">
        <BzsThemeScope Mode="@_scopeMode">
            <BzsButton>Scoped action</BzsButton>
        </BzsThemeScope>
        <BzsButton>Parent action</BzsButton>
        <BzsThemeProvider Material="BzsMaterial.Solid">
            <BzsThemeScope Mode="BzsThemeMode.Dark">
                <BzsButton>Independent action</BzsButton>
            </BzsThemeScope>
        </BzsThemeProvider>
    </BzsThemeProvider>
    <ExportReady />

    @code {
        [Parameter] public bool External { get; set; }
        [Parameter] public string? StyleNonce { get; set; }

        private BzsThemeMode _parentMode = BzsThemeMode.Light;
        private BzsThemeMode? _scopeMode = BzsThemeMode.Dark;

        private void InheritMode() => _scopeMode = null;
        private void DarkenParent() => _parentMode = BzsThemeMode.Dark;
    }
    """);

File.WriteAllText(Path.Combine(host, "Components", "Pages", "ThemeExports.razor"), """
    @page "/exports/typed"
    @page "/exports/external"
    @inject NavigationManager Navigation

    <PageTitle>Theme export</PageTitle>
    @if (External)
    {
        <HeadContent><link href="project-theme.css" rel="stylesheet" /></HeadContent>
    }

    @if (Scopes)
    {
        <ExportThemeScopes External="External" StyleNonce="@(External ? null : Nonce)" @rendermode="InteractiveServer" />
    }
    else if (Ribbon && External)
    {
        <ExportExternalLightRibbon @rendermode="InteractiveServer" />
        <ExportExternalDarkRibbon @rendermode="InteractiveServer" />
    }
    else if (Ribbon)
    {
        <ExportTypedLightRibbon StyleNonce="@Nonce" @rendermode="InteractiveServer" />
        <ExportTypedDarkRibbon StyleNonce="@Nonce" @rendermode="InteractiveServer" />
    }
    else if (!External)
    {
        <ExportTypedLight StyleNonce="@Nonce" @rendermode="InteractiveServer" />
        <ExportTypedDark StyleNonce="@Nonce" @rendermode="InteractiveServer" />
    }
    else
    {
        <ExportExternalLight @rendermode="InteractiveServer" />
        <ExportExternalDark @rendermode="InteractiveServer" />
    }

    @if (!Scopes)
    {
        <ExportReady @rendermode="InteractiveServer" />
    }

    @code {
        [SupplyParameterFromQuery] private bool Scopes { get; set; }
        [SupplyParameterFromQuery] private bool Ribbon { get; set; }
        [CascadingParameter] private HttpContext HttpContext { get; set; } = default!;
        private bool External => new Uri(Navigation.Uri).AbsolutePath.EndsWith("/external", StringComparison.Ordinal);
        private string Nonce => (string)HttpContext.Items["ExportNonce"]!;
    }
    """);
