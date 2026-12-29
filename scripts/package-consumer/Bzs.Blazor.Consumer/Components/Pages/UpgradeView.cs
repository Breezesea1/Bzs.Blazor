using System.Text.Json;
using Bzs.Blazor;

namespace Bzs.Blazor.Consumer.Components.Pages;

// This is one application's saved schema. It is deliberately kept out of the runtime.
internal static class UpgradeView
{
    internal const string Original = """
        {
          "version":"0.7.0",
          "columns":[
            {"key":"owner","width":160},
            {"key":"retired","hidden":true},
            {"key":"name","width":210}
          ]
        }
        """;

    internal static BzsSize Size(int ordinal) => ordinal switch
    {
        0 => BzsSize.Small,
        1 => BzsSize.Medium,
        2 => BzsSize.Large,
        _ => throw new FormatException("Unsupported 0.7.0 size."),
    };

    internal static BzsGridLayout ConvertColumns(string json)
    {
        try
        {
            using var settings = JsonDocument.Parse(json);
            var root = settings.RootElement;
            if (root.GetProperty("version").GetString() != "0.7.0")
                throw new FormatException("Unknown layout version.");

            var order = new List<string>();
            var columns = new List<BzsGridColumnLayout>();
            foreach (var entry in root.GetProperty("columns").EnumerateArray())
            {
                var originalKey = entry.GetProperty("key").GetString();
                if (string.IsNullOrWhiteSpace(originalKey))
                    throw new FormatException("Missing column key.");
                var key = originalKey switch
                {
                    "owner" or "lead" => "lead",
                    "name" => "name",
                    "region" => "region",
                    _ => null,
                };
                if (key is null) continue;
                if (order.Contains(key)) throw new FormatException("Duplicate column after renaming.");
                order.Add(key);
                double? width = entry.TryGetProperty("width", out var w) ? w.GetDouble() : null;
                if (width is < 48 or > 1600) throw new FormatException("Invalid stored width.");
                bool? visible = entry.TryGetProperty("hidden", out var h) ? !h.GetBoolean() : null;
                columns.Add(new BzsGridColumnLayout(key, width, visible));
            }
            if (columns.Count == 3 && columns.All(column => column.Visible is false))
                throw new FormatException("No visible columns.");

            return new BzsGridLayout(columns, order);
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new FormatException("Invalid saved columns.", ex);
        }
    }
}
