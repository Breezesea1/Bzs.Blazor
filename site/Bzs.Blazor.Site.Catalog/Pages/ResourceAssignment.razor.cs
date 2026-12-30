namespace Bzs.Blazor.Site.Client.Pages;

public sealed partial class ResourceAssignment
{
    private static readonly string Source = ReadSource();

    private static string T(string zh, string en) => Components.ResourceAssignmentForm.T(zh, en);

    private static string ReadSource()
    {
        const string name = "Scenario.ResourceAssignmentForm.razor";
        using var stream = typeof(ResourceAssignment).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"Missing embedded Razor example {name}.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
