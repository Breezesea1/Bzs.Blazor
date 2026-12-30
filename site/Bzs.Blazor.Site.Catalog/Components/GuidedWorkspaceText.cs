using System.Globalization;

namespace Bzs.Blazor.Site.Client.Components;

internal static class GuidedWorkspaceText
{
    internal static string T(string chinese, string english) =>
        DemoCulture.IsChinese(CultureInfo.CurrentUICulture.Name) ? chinese : english;
}
