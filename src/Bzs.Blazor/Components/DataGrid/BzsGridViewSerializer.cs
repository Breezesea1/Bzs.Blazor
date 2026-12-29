using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace Bzs.Blazor;

/// <summary>Reads and writes separate, versioned Grid Layout and Grid Query documents.</summary>
public static class BzsGridViewSerializer
{
    private const int Version = 1;

    /// <summary>Writes the layout and its sparse column overrides as JSON.</summary>
    public static string SerializeLayout(BzsGridLayout layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        return JsonSerializer.Serialize(new GridLayoutDocument(Version, layout), GridViewJsonContext.Default.GridLayoutDocument);
    }

    /// <summary>Reads a layout document. Throws <see cref="JsonException" /> for invalid or unsupported documents.</summary>
    public static BzsGridLayout DeserializeLayout(string json)
    {
        var document = Read(json, GridViewJsonContext.Default.GridLayoutDocument);
        return document is { Version: Version, Layout: { } layout }
            ? layout
            : throw new JsonException("Unsupported or missing Grid Layout document version.");
    }

    /// <summary>Writes the accepted query and its typed filters and sorts as JSON.</summary>
    public static string SerializeQuery(BzsGridQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);
        return JsonSerializer.Serialize(new GridQueryDocument(Version, query), GridViewJsonContext.Default.GridQueryDocument);
    }

    /// <summary>Reads a query document. Throws <see cref="JsonException" /> for invalid or unsupported documents.</summary>
    public static BzsGridQuery DeserializeQuery(string json)
    {
        var document = Read(json, GridViewJsonContext.Default.GridQueryDocument);
        return document is { Version: Version, Query: { } query }
            ? query
            : throw new JsonException("Unsupported or missing Grid Query document version.");
    }

    private static TDocument? Read<TDocument>(string json, JsonTypeInfo<TDocument> contract)
    {
        ArgumentNullException.ThrowIfNull(json);
        try
        {
            return JsonSerializer.Deserialize(json, contract);
        }
        catch (ArgumentException error)
        {
            throw new JsonException("The document contains invalid grid settings.", error);
        }
        catch (NotSupportedException error)
        {
            throw new JsonException("The document contains an unsupported grid setting.", error);
        }
    }
}

internal sealed record GridLayoutDocument(int Version, BzsGridLayout Layout);

internal sealed record GridQueryDocument(int Version, BzsGridQuery Query);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull, AllowDuplicateProperties = false,
    RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(GridLayoutDocument))]
[JsonSerializable(typeof(GridQueryDocument))]
internal sealed partial class GridViewJsonContext : JsonSerializerContext;
