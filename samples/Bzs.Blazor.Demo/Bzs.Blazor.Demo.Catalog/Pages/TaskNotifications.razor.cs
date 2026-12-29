using System.Globalization;
using Bzs.Blazor.Demo.Client.Examples;

namespace Bzs.Blazor.Demo.Client.Pages;

public sealed partial class TaskNotifications
{
    internal static string ExampleSource { get; } = ReadExampleSource();

    private static string T(string zh, string en) =>
        DemoCulture.IsChinese(CultureInfo.CurrentUICulture.Name) ? zh : en;

    private static string ReadExampleSource()
    {
        const string name = "Reference.TaskNotificationsExample.razor";
        using var stream = typeof(TaskNotificationsExample).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"Missing embedded Razor example {name}.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
