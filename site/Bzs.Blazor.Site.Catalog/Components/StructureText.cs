namespace Bzs.Blazor.Site.Client.Components;

internal static class StructureText
{
    internal static string Translate(string english, string chinese) =>
        System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh" ? chinese : english;
}
