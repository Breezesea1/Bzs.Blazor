using System.Globalization;
using System.Resources;

namespace Bzs.Blazor;

internal static class BzsDateEntryResources
{
    private static readonly ResourceManager Resources = new(
        "Bzs.Blazor.Localization.BzsDateEntryResources", typeof(BzsDateEntryResources).Assembly);

    internal static string Get(CultureInfo? culture, string key, params object[] arguments)
    {
        var text = Resources.GetString(key, culture ?? CultureInfo.CurrentUICulture) ?? key;
        return arguments.Length == 0 ? text : string.Format(culture ?? CultureInfo.CurrentCulture, text, arguments);
    }
}
