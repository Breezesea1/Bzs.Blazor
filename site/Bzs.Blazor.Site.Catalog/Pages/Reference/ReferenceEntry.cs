using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using Bzs.Blazor.Site.Client.Examples;
using Microsoft.AspNetCore.Components;

namespace Bzs.Blazor.Site.Client;

internal sealed record ReferenceText(string Chinese, string English)
{
    internal string Value => DemoCulture.IsChinese(CultureInfo.CurrentUICulture.Name) ? Chinese : English;
}

internal sealed class ReferenceEntry
{
    private readonly ReferenceText _label;
    private readonly ReferenceText _setting;
    private readonly ReferenceText _usage;
    private readonly ReferenceText _keyboard;
    private readonly ReferenceText _parameters;
    private readonly string _example;
    private readonly bool _effects;

    internal ReferenceEntry(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] Type control,
        string slug, string folder, DemoCatalogDestination group, string related, string example,
        RenderFragment<bool> preview, ReferenceText label, ReferenceText setting, ReferenceText usage,
        ReferenceText parameters, ReferenceText keyboard)
    {
        _label = label;
        _setting = setting;
        _usage = usage;
        _parameters = parameters;
        _keyboard = keyboard;
        _example = example;
        _effects = control.Assembly != typeof(BzsButton).Assembly;
        ComponentName = control.Name.Split('`')[0];
        Slug = slug;
        Destination = new("component-" + slug, "components/" + slug, group.Icon);
        Source = $"https://github.com/Breezesea1/Bzs.Blazor/tree/main/src/{control.Assembly.GetName().Name}/Components/{folder}";
        Group = group;
        RelatedSlug = related;
        Preview = preview;
        Api = control.GetProperties(BindingFlags.Instance | BindingFlags.Public)
            .Where(p => p.IsDefined(typeof(ParameterAttribute)))
            .Select(p => new ReferenceParameter(p.Name, p.PropertyType, p.IsDefined(typeof(EditorRequiredAttribute))))
            .OrderByDescending(p => p.Required).ThenBy(p => p.Name, StringComparer.Ordinal)
            .ToArray();
    }

    internal bool RequiresEffects => _effects;
    internal string ComponentName { get; }
    internal string Name => _label.Value;
    internal string Setting => _setting.Value;
    internal string Usage => _usage.Value;
    internal string Parameters => _parameters.Value;
    internal string Keyboard => _keyboard.Value;
    internal string Slug { get; }
    internal string Source { get; }
    internal string RelatedSlug { get; }
    internal DemoCatalogDestination Destination { get; }
    internal DemoCatalogDestination Group { get; }
    internal RenderFragment<bool> Preview { get; }
    internal IReadOnlyList<ReferenceParameter> Api { get; }

    // The compiled example itself supplies the snippet. Only its inherited
    // settings are replaced, so the result works without any Catalog code.
    internal string Snippet(bool alternate, BzsThemeMode? mode, BzsMaterial material)
    {
        using var stream = typeof(ReferenceExample).Assembly.GetManifestResourceStream($"Reference.{_example}.razor")
            ?? throw new InvalidOperationException($"Missing source for {ComponentName}.");
        using var reader = new StreamReader(stream);
        var source = reader.ReadToEnd().ReplaceLineEndings("\n").Trim();
        var parts = source.Split("@code {", 2, StringSplitOptions.None);
        var lines = parts[0].Trim().Split('\n');
        var directives = lines.TakeWhile(line => line.StartsWith("@inject ") || line.StartsWith("@using ")).ToArray();
        var body = string.Join("\n", lines.Skip(directives.Length).SkipWhile(string.IsNullOrWhiteSpace)
            .Select(line => line.Length == 0 ? "" : "    " + line));
        var imports = new List<string> { "@using Bzs.Blazor" };
        if (_effects) imports.Add("@using Bzs.Blazor.Effects");
        imports.AddRange(directives);
        // No choice means the example inherits the consumer's current mode.
        var scheme = mode is null ? string.Empty : $" Mode=\"BzsThemeMode.{mode}\"";
        var content = $"{string.Join("\n", imports)}\n\n<BzsThemeScope{scheme} Material=\"BzsMaterial.{material}\">\n{body}\n</BzsThemeScope>";
        var members = parts.Length == 2 ? parts[1].TrimEnd()[..^1].TrimEnd() : "";
        if (source.Contains("Alternate", StringComparison.Ordinal))
            members += $"\n    private bool Alternate = {(alternate ? "true" : "false")};";
        if (source.Contains("L(", StringComparison.Ordinal))
        {
            var language = DemoCulture.IsChinese(CultureInfo.CurrentUICulture.Name) ? "zh" : "en";
            members += $"\n    private static string L(string zh, string en) => {language};";
        }
        return members.Length == 0 ? content : content + "\n\n@code {" + members + "\n}";
    }
}

internal sealed record ReferenceParameter(string Name, Type Type, bool Required)
{
    internal bool IsEvent => Type == typeof(EventCallback) ||
        (Type.IsGenericType && Type.GetGenericTypeDefinition() == typeof(EventCallback<>));

    internal bool IsTemplate => Type == typeof(RenderFragment) ||
        (Type.IsGenericType && Type.GetGenericTypeDefinition() == typeof(RenderFragment<>));

    internal string DisplayType => Format(Type);

    private static string Format(Type type)
    {
        if (type.IsArray) return Format(type.GetElementType()!) + "[]";
        if (Nullable.GetUnderlyingType(type) is { } value) return Format(value) + "?";
        if (type.IsGenericType)
            return type.Name.Split('`')[0] + "<" + string.Join(", ", type.GenericTypeArguments.Select(Format)) + ">";
        return type == typeof(string) ? "string" : type == typeof(bool) ? "bool" :
            type == typeof(int) ? "int" : type == typeof(double) ? "double" : type.Name;
    }
}
