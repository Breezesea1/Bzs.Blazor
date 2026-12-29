namespace Bzs.Blazor.Demo.Client.Components;

internal static class GuideExamples
{
    internal static string InstallCore =>
        $"dotnet add package Bzs.Blazor --version {DemoReleaseCatalog.Latest.Version}";
    internal static string InstallEffects =>
        $"dotnet add package Bzs.Blazor.Effects --version {DemoReleaseCatalog.Latest.Version} --source ./packages --no-restore\n" +
        "dotnet restore -p:RestoreAdditionalProjectSources=./packages";

    internal const string Registration = "using Bzs.Blazor;\n\nbuilder.Services.AddBzsBlazor();";
    internal const string Styles = """
        <link rel="stylesheet" href="_content/Bzs.Blazor/bzs.blazor.css" />
        <link rel="stylesheet" href="YourApp.styles.css" />
        """;

    internal const string Halo = """
        @using Bzs.Blazor
        @using Bzs.Blazor.Effects

        <BzsHalo>
            <BzsSurface Level="BzsSurfaceLevel.Raised">
                <h2>Orion</h2>
                <BzsButton Click="MarkReady">@Label</BzsButton>
            </BzsSurface>
        </BzsHalo>

        @code {
            private string Label = "Review";
            private void MarkReady() => Label = "Ready";
        }
        """;

    internal static string QuickStart(bool chinese) => $$"""
        @using Bzs.Blazor

        <BzsThemeProvider Mode="BzsThemeMode.System">
            <BzsSurface Level="BzsSurfaceLevel.Raised">
                <BzsTextInput Label="{{(chinese ? "项目名称" : "Project name")}}" @bind-Value="_name"
                              UpdateMode="BzsInputUpdateMode.Input" />
                <BzsButton Click="Save" Disabled="@string.IsNullOrWhiteSpace(_name)">
                    {{(chinese ? "保存草稿" : "Save draft")}}
                </BzsButton>
                <p role="status">@_saved</p>
            </BzsSurface>
        </BzsThemeProvider>

        @code {
            private string? _name = "Orion";
            private string? _saved;
            private void Save() => _saved = _name?.Trim();
        }
        """;
}
