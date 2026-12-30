using System.Globalization;

namespace Bzs.Blazor.Site.Client;

internal static class CollectionDemoCopy
{
    internal static string Copy(string english, string chinese) =>
        DemoCulture.IsChinese(CultureInfo.CurrentUICulture.Name) ? chinese : english;
}
