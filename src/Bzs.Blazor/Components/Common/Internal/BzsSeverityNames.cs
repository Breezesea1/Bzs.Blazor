namespace Bzs.Blazor;

internal static class BzsSeverityNames
{
    public static string Name(BzsSeverity severity) => severity switch
    {
        BzsSeverity.Information => "information",
        BzsSeverity.Success => "success",
        BzsSeverity.Warning => "warning",
        BzsSeverity.Error => "error",
        _ => throw new ArgumentOutOfRangeException(nameof(severity), severity, "The severity is not supported."),
    };

    public static string Color(BzsSeverity severity) => severity == BzsSeverity.Information ? "info" : Name(severity);

    public static BzsIconData Icon(BzsSeverity severity) => severity switch
    {
        BzsSeverity.Information => BzsIcons.Info,
        BzsSeverity.Success => BzsIcons.Success,
        BzsSeverity.Warning => BzsIcons.Warning,
        BzsSeverity.Error => BzsIcons.Error,
        _ => throw new ArgumentOutOfRangeException(nameof(severity), severity, "The severity is not supported."),
    };

    public static bool IsAssertive(BzsSeverity severity) => severity == BzsSeverity.Error;
}
