using System.Globalization;
using System.Resources;

namespace Bzs.Blazor.Components.Structure;

internal static class BzsStructureResources
{
    private static readonly ResourceManager Resources = new(typeof(BzsStructureResources));

    internal static string Get(string key) => Resources.GetString(key, CultureInfo.CurrentUICulture) ?? key;

    internal static string Format(string key, params object[] arguments) =>
        string.Format(CultureInfo.CurrentCulture, Get(key), arguments);
}
