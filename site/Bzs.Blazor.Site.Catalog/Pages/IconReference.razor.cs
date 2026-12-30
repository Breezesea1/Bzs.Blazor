using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Bzs.Blazor.Site.Client.Pages;

public sealed partial class IconReference
{
    private const string SourceUrl = "https://github.com/Breezesea1/Bzs.Blazor/tree/main/src/Bzs.Blazor/Components/Icon";

    private static readonly IReadOnlyList<DemoCatalogDestination> Related =
    [
        DemoCatalogDestinations.Feedback,
        DemoCatalogDestinations.ThemeFoundation,
    ];

    private static readonly IconGlyph Info = new(nameof(BzsIcons.Info), BzsIcons.Info);

    private static readonly IconGlyph[] Glyphs =
    [
        Info,
        new(nameof(BzsIcons.Success), BzsIcons.Success),
        new(nameof(BzsIcons.Warning), BzsIcons.Warning),
        new(nameof(BzsIcons.Error), BzsIcons.Error),
        new(nameof(BzsIcons.Calendar), BzsIcons.Calendar),
        new(nameof(BzsIcons.Check), BzsIcons.Check),
        new(nameof(BzsIcons.Close), BzsIcons.Close),
        new(nameof(BzsIcons.Search), BzsIcons.Search),
        new(nameof(BzsIcons.Filter), BzsIcons.Filter),
        new(nameof(BzsIcons.Refresh), BzsIcons.Refresh),
        new(nameof(BzsIcons.Columns), BzsIcons.Columns),
        new(nameof(BzsIcons.Menu), BzsIcons.Menu),
        new(nameof(BzsIcons.Package), BzsIcons.Package),
        new(nameof(BzsIcons.Eye), BzsIcons.Eye),
        new(nameof(BzsIcons.EyeOff), BzsIcons.EyeOff),
        new(nameof(BzsIcons.Loader), BzsIcons.Loader),
        new(nameof(BzsIcons.ChevronLeft), BzsIcons.ChevronLeft),
        new(nameof(BzsIcons.ChevronRight), BzsIcons.ChevronRight),
        new(nameof(BzsIcons.ChevronUp), BzsIcons.ChevronUp),
        new(nameof(BzsIcons.ChevronDown), BzsIcons.ChevronDown),
    ];

    private static readonly IReadOnlyList<BzsSelectOption<BzsSize>> SizeOptions =
    [
        new(BzsSize.Small, "16 px"),
        new(BzsSize.Medium, "20 px"),
        new(BzsSize.Large, "24 px"),
    ];

    private readonly IReadOnlyList<BzsSelectOption<IconGlyph>> _glyphOptions = Glyphs
        .Select(glyph => new BzsSelectOption<IconGlyph>(glyph, glyph.Label, valueText: glyph.Name)
        {
            Icon = glyph.Geometry,
        })
        .ToArray();

    private IconGlyph _glyph = Info;
    private BzsSize _size = BzsSize.Medium;
    private bool _isMeaningful = true;
    private string? _accessibleName = DemoText.Icon.InitialName;

    private static IReadOnlyList<BzsSelectOption<bool>> PurposeOptions =>
    [
        new(true, DemoText.Icon.Meaningful, valueText: "meaningful"),
        new(false, DemoText.Icon.Decorative, valueText: "decorative"),
    ];

    private string? EffectiveName => _isMeaningful && !string.IsNullOrWhiteSpace(_accessibleName)
        ? _accessibleName.Trim()
        : null;

    private static string SizeParameter => DemoCulture.IsChinese(CultureInfo.CurrentUICulture.Name)
        ? "图标默认继承当前字号（1em）。在默认根字号下，Small、Medium 和 Large 分别对应 16、20 和 24 px。"
        : "The icon inherits the surrounding font size (1em) by default. At the default root font size, Small, Medium, and Large are 16, 20, and 24 px.";

    private string SelectedSizeLabel => SizeOptions.First(option => option.Value == _size).Label;

    private string Snippet
    {
        get
        {
            var name = EffectiveName is { } value ? $" AccessibleName=\"{ToRazorValue(value)}\"" : string.Empty;
            return $"<BzsIcon Icon=\"{_glyph.Expression}\"{name} Size=\"{nameof(BzsSize)}.{_size}\" />";
        }
    }

    private static string ToRazorValue(string value) => value.Any(character =>
            char.IsControl(character) || character is '"' or '@' or '&' or '<' or '>')
        ? $"@(\"{JsonEncodedText.Encode(value, JavaScriptEncoder.UnsafeRelaxedJsonEscaping)}\")"
        : value;

    private void SetGlyph(IconGlyph glyph)
    {
        if (_accessibleName == _glyph.Label)
        {
            _accessibleName = glyph.Label;
        }

        _glyph = glyph;
    }

    private sealed record IconGlyph(string Name, BzsIconData Geometry)
    {
        public string Expression => $"{nameof(BzsIcons)}.{Name}";

        public string Label => DemoText.Icon.GlyphLabel(Name);
    }
}
