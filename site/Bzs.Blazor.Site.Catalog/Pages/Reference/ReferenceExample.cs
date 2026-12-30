using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace Bzs.Blazor.Site.Client.Examples;

/// <summary>Common settings for the examples. The copied source supplies local equivalents.</summary>
public abstract class ReferenceExample : ComponentBase
{
    [Parameter] public bool Alternate { get; set; }

    protected static string L(string chinese, string english) =>
        DemoCulture.IsChinese(CultureInfo.CurrentUICulture.Name) ? chinese : english;
}
