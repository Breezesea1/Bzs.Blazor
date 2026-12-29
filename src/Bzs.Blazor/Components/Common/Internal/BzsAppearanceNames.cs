namespace Bzs.Blazor;

internal static class BzsAppearanceNames
{
    public static string Name<T>(T value) where T : struct, Enum
    {
        if (!Enum.IsDefined(value))
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, "Unknown appearance choice.");
        }

        return value.ToString() switch
        {
            "ExtraSmall" => "extra-small",
            "ExtraLarge" => "extra-large",
            var name => name.ToLowerInvariant(),
        };
    }

    public static void Set<T>(Dictionary<string, object> attributes, string name, T? value)
        where T : struct, Enum
    {
        if (value is { } choice)
        {
            attributes["data-bzs-" + name] = Name(choice);
        }
    }
}
