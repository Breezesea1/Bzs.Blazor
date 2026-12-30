using System.Globalization;

namespace Bzs.Blazor.Site.Client.Pages;

public sealed partial class BatchDetails
{
    private BzsDataGridAggregate _summary = BzsDataGridAggregate.Sum;

    private static string T(string zh, string en) => DemoCulture.IsChinese(CultureInfo.CurrentUICulture.Name) ? zh : en;
}
