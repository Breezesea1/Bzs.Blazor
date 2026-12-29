using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;

namespace Bzs.Blazor.PackageConsumerTests;

internal static class StaticWebAssetIntegrityVerifier
{
    private const string PackageAssetPrefix = "staticwebassets/";

    public static void Verify(string packagePath, string endpointManifestPath)
    {
        if (!File.Exists(packagePath))
        {
            throw new InvalidDataException($"Package was not found at '{packagePath}'.");
        }

        if (!File.Exists(endpointManifestPath))
        {
            throw new InvalidDataException(
                $"Static web asset endpoint manifest was not found at '{endpointManifestPath}'.");
        }

        using var archive = ZipFile.OpenRead(packagePath);
        var runtimeAssetPrefix = GetRuntimeAssetPrefix(archive);
        var packagedAssets = archive.Entries
            .Where(entry => entry.FullName.StartsWith(PackageAssetPrefix, StringComparison.Ordinal)
                && IsCssOrJavaScript(entry.FullName))
            .ToDictionary(entry => entry.FullName, StringComparer.Ordinal);

        if (packagedAssets.Count == 0)
        {
            throw new InvalidDataException("Package contains no CSS or JavaScript static web assets.");
        }

        using var manifest = ReadEndpointManifest(endpointManifestPath);
        if (manifest.RootElement.ValueKind != JsonValueKind.Object
            || !manifest.RootElement.TryGetProperty("Endpoints", out var endpoints)
            || endpoints.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidDataException(
                $"Static web asset endpoint manifest '{endpointManifestPath}' has no Endpoints array.");
        }

        var integrityByPackageEntry = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        foreach (var endpoint in endpoints.EnumerateArray())
        {
            if (!TryGetString(endpoint, "AssetFile", out var assetFile) || string.IsNullOrWhiteSpace(assetFile))
            {
                throw new InvalidDataException(
                    $"Static web asset endpoint manifest '{endpointManifestPath}' has an endpoint without an AssetFile.");
            }

            // AssetFile identifies the packaged bytes behind every fingerprinted and logical route.
            if (!assetFile.StartsWith(runtimeAssetPrefix, StringComparison.Ordinal)
                || !IsCssOrJavaScript(assetFile)
                || HasContentEncoding(endpoint))
            {
                continue;
            }

            var packageEntry = PackageAssetPrefix + assetFile[runtimeAssetPrefix.Length..];
            if (!packagedAssets.ContainsKey(packageEntry))
            {
                throw new InvalidDataException(
                    $"Static web asset metadata references missing package entry '{packageEntry}'.");
            }

            var integrityValues = GetEndpointPropertyValues(endpoint, "integrity");
            if (integrityValues.Count != 1 || string.IsNullOrWhiteSpace(integrityValues[0]))
            {
                throw new InvalidDataException(
                    $"Static web asset metadata for '{packageEntry}' must declare exactly one integrity value.");
            }

            if (!integrityByPackageEntry.TryGetValue(packageEntry, out var values))
            {
                values = new HashSet<string>(StringComparer.Ordinal);
                integrityByPackageEntry.Add(packageEntry, values);
            }

            values.Add(integrityValues[0]);
        }

        foreach (var (entryName, entry) in packagedAssets)
        {
            if (!integrityByPackageEntry.TryGetValue(entryName, out var integrityValues))
            {
                throw new InvalidDataException(
                    $"Package entry '{entryName}' has no uncompressed endpoint integrity metadata.");
            }

            if (integrityValues.Count != 1)
            {
                throw new InvalidDataException(
                    $"Package entry '{entryName}' has conflicting endpoint integrity values.");
            }

            using var entryStream = entry.Open();
            var expectedIntegrity = "sha256-" + Convert.ToBase64String(SHA256.HashData(entryStream));
            var actualIntegrity = integrityValues.Single();
            if (!string.Equals(actualIntegrity, expectedIntegrity, StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    $"Package entry '{entryName}' does not match endpoint integrity metadata. "
                    + $"Expected '{expectedIntegrity}', found '{actualIntegrity}'.");
            }
        }
    }

    private static JsonDocument ReadEndpointManifest(string path)
    {
        using var stream = File.OpenRead(path);
        try
        {
            return JsonDocument.Parse(stream);
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException($"Static web asset endpoint manifest '{path}' is not valid JSON.", exception);
        }
    }

    private static string GetRuntimeAssetPrefix(ZipArchive archive)
    {
        var nuspecs = archive.Entries
            .Where(entry => !entry.FullName.Contains('/')
                && entry.FullName.EndsWith(".nuspec", StringComparison.OrdinalIgnoreCase))
            .ToArray();
        if (nuspecs.Length != 1)
        {
            throw new InvalidDataException("Package must contain exactly one root .nuspec file.");
        }

        using var stream = nuspecs[0].Open();
        XElement nuspec;
        try
        {
            nuspec = XElement.Load(stream);
        }
        catch (XmlException exception)
        {
            throw new InvalidDataException($"Package metadata '{nuspecs[0].FullName}' is malformed.", exception);
        }

        var ns = nuspec.Name.Namespace;
        var ids = nuspec.Elements(ns + "metadata").Elements(ns + "id").ToArray();
        if (nuspec.Name.LocalName != "package" || ids.Length != 1 || string.IsNullOrWhiteSpace(ids[0].Value))
        {
            throw new InvalidDataException("Package .nuspec must declare exactly one package ID.");
        }

        var id = ids[0].Value.Trim();
        if (id.Equals("Bzs.Blazor", StringComparison.OrdinalIgnoreCase))
        {
            return "_content/Bzs.Blazor/";
        }

        if (id.Equals("Bzs.Blazor.Effects", StringComparison.OrdinalIgnoreCase))
        {
            return "_content/Bzs.Blazor.Effects/";
        }

        throw new InvalidDataException($"Package ID '{id}' is unsupported for static web asset integrity verification.");
    }

    private static bool IsCssOrJavaScript(string path) =>
        path.EndsWith(".css", StringComparison.Ordinal)
        || path.EndsWith(".js", StringComparison.Ordinal);

    private static bool HasContentEncoding(JsonElement endpoint) =>
        HasNamedItem(endpoint, "Selectors", "Content-Encoding")
        || HasNamedItem(endpoint, "ResponseHeaders", "Content-Encoding");

    private static bool HasNamedItem(JsonElement endpoint, string collectionName, string expectedName)
    {
        if (!endpoint.TryGetProperty(collectionName, out var items)
            || items.ValueKind != JsonValueKind.Array)
        {
            return false;
        }

        return items.EnumerateArray().Any(item =>
            TryGetString(item, "Name", out var name)
            && string.Equals(name, expectedName, StringComparison.OrdinalIgnoreCase));
    }

    private static List<string> GetEndpointPropertyValues(
        JsonElement endpoint,
        string expectedName)
    {
        if (!endpoint.TryGetProperty("EndpointProperties", out var properties)
            || properties.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        return properties.EnumerateArray()
            .Where(property =>
                TryGetString(property, "Name", out var name)
                && string.Equals(name, expectedName, StringComparison.Ordinal))
            .Select(property =>
                TryGetString(property, "Value", out var value) ? value : string.Empty)
            .ToList();
    }

    private static bool TryGetString(JsonElement element, string propertyName, out string value)
    {
        value = string.Empty;
        if (element.ValueKind != JsonValueKind.Object
            || !element.TryGetProperty(propertyName, out var property)
            || property.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        value = property.GetString() ?? string.Empty;
        return true;
    }
}
