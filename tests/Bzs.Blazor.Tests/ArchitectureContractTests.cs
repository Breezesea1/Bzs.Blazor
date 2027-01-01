using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.AspNetCore.Components;

namespace Bzs.Blazor.Tests;

/// <summary>
/// Executable architecture, packaging, styling, JS-interop, and host-boundary
/// checks enforced automatically during fast verification.
/// </summary>
public sealed partial class ArchitectureContractTests
{
    private static readonly string RepoRoot = LocateRepositoryRoot();

    private static readonly HashSet<string> FormWrapperExclusions = new(StringComparer.Ordinal)
    {
        "BzsField",
        "BzsDropZone",
    };

    private static readonly HashSet<string> CssClassAllowlist = new(StringComparer.Ordinal)
    {
        ".invalid",
    };

    private static readonly HashSet<string> CoreRawColorAllowlist = new(StringComparer.OrdinalIgnoreCase)
    {
        "src/Bzs.Blazor/Components/Form/BzsToggle.razor.css",
    };

    [Fact]
    public void PublicTypesStayInTheirPackageRootNamespace()
    {
        var packages = new (Assembly Assembly, string ExpectedNamespace)[]
        {
            (typeof(BzsComponentBase).Assembly, "Bzs.Blazor"),
            (typeof(Effects.BzsHalo).Assembly, "Bzs.Blazor.Effects"),
        };

        var violations = new List<string>();
        foreach (var (assembly, expectedNamespace) in packages)
        {
            foreach (var type in assembly.GetExportedTypes())
            {
                if (type.Name == "_Imports")
                {
                    continue;
                }

                if (!string.Equals(type.Namespace, expectedNamespace, StringComparison.Ordinal))
                {
                    violations.Add($"{assembly.GetName().Name}: {type.FullName} (expected {expectedNamespace})");
                }
            }
        }

        Assert.True(
            violations.Count == 0,
            $"Public types must stay in their package root namespace:{Environment.NewLine}{string.Join(Environment.NewLine, violations)}");
    }

    [Fact]
    public void ConcretePublicComponentsUseBzsPrefix()
    {
        var assemblies = new[] { typeof(BzsComponentBase).Assembly, typeof(Effects.BzsHalo).Assembly };
        var violations = assemblies
            .SelectMany(assembly => assembly.GetExportedTypes())
            .Where(type => !type.IsAbstract
                && type.Name != "_Imports"
                && typeof(IComponent).IsAssignableFrom(type)
                && !type.Name.StartsWith("Bzs", StringComparison.Ordinal))
            .Select(type => type.FullName!)
            .ToArray();

        Assert.True(
            violations.Length == 0,
            $"Public components must use the Bzs prefix: {string.Join(", ", violations)}");
    }

    [Fact]
    public void ComponentRazorFilesHaveMatchingCodeBehind()
    {
        var roots = new[]
        {
            Path.Combine(RepoRoot, "src", "Bzs.Blazor", "Components"),
            Path.Combine(RepoRoot, "src", "Bzs.Blazor.Effects", "Components"),
        };

        var missing = roots
            .SelectMany(root => Directory.EnumerateFiles(root, "*.razor", SearchOption.AllDirectories))
            .Where(file => !File.Exists(file + ".cs"))
            .Select(RelativePath)
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.True(
            missing.Length == 0,
            $"Public component .razor files must have matching .razor.cs files: {string.Join(", ", missing)}");
    }

    [Fact]
    public void FormControlsDeriveFromBzsInputBase()
    {
        var formDir = Path.Combine(RepoRoot, "src", "Bzs.Blazor", "Components", "Form");
        var coreAssembly = typeof(BzsComponentBase).Assembly;

        var violations = new List<string>();
        foreach (var razorFile in Directory.EnumerateFiles(formDir, "*.razor", SearchOption.TopDirectoryOnly))
        {
            var componentName = Path.GetFileNameWithoutExtension(razorFile);
            if (FormWrapperExclusions.Contains(componentName))
            {
                continue;
            }

            var type = coreAssembly.GetExportedTypes()
                .FirstOrDefault(candidate =>
                    candidate.Name == componentName
                    || candidate.Name.StartsWith(componentName + "`", StringComparison.Ordinal));

            if (type is null)
            {
                continue;
            }

            if (!DerivesFromGenericDefinition(type, typeof(BzsInputBase<>)))
            {
                violations.Add(type.FullName ?? componentName);
            }
        }

        Assert.True(
            violations.Count == 0,
            $"Form controls must derive from BzsInputBase<TValue>: {string.Join(", ", violations)}");
    }

    [Fact]
    public void PackageDependenciesRespectCoreAndEffectsBoundary()
    {
        var coreCsproj = Path.Combine(RepoRoot, "src", "Bzs.Blazor", "Bzs.Blazor.csproj");
        var effectsCsproj = Path.Combine(RepoRoot, "src", "Bzs.Blazor.Effects", "Bzs.Blazor.Effects.csproj");

        var coreDoc = XDocument.Load(coreCsproj);
        var coreProjectRefs = coreDoc.Descendants("ProjectReference")
            .Select(element => (string?)element.Attribute("Include") ?? string.Empty)
            .ToArray();
        Assert.True(coreProjectRefs.Length == 0, $"Bzs.Blazor must not have ProjectReferences: {string.Join(", ", coreProjectRefs)}");

        var coreThirdParty = coreDoc.Descendants("PackageReference")
            .Select(element => (string?)element.Attribute("Include") ?? string.Empty)
            .Where(name => !name.StartsWith("Microsoft.", StringComparison.Ordinal))
            .ToArray();
        Assert.True(coreThirdParty.Length == 0, $"Bzs.Blazor must not add non-Microsoft packages: {string.Join(", ", coreThirdParty)}");

        var effectsDoc = XDocument.Load(effectsCsproj);
        var effectsProjectRefs = effectsDoc.Descendants("ProjectReference")
            .Select(element => ((string?)element.Attribute("Include") ?? string.Empty).Replace('/', '\\'))
            .ToArray();
        Assert.Equal([@"..\Bzs.Blazor\Bzs.Blazor.csproj"], effectsProjectRefs);

        var effectsThirdParty = effectsDoc.Descendants("PackageReference")
            .Select(element => (string?)element.Attribute("Include") ?? string.Empty)
            .Where(name => !name.StartsWith("Microsoft.", StringComparison.Ordinal))
            .ToArray();
        Assert.True(effectsThirdParty.Length == 0, $"Bzs.Blazor.Effects must not add non-Microsoft packages: {string.Join(", ", effectsThirdParty)}");

        var disableBundling = effectsDoc.Descendants("DisableScopedCssBundling").FirstOrDefault()?.Value;
        Assert.Equal("true", disableBundling);
    }

    [Fact]
    public void SrcCssUsesBzsPrefixesAndHasNoGlobalResets()
    {
        var cssFiles = EnumerateSrcFiles("*.css");
        var nonBzsProps = new List<string>();
        var nonBzsClasses = new List<string>();
        var globalResets = new List<string>();
        var coreRawColors = new List<string>();

        foreach (var file in cssFiles)
        {
            var rel = RelativePath(file);
            var raw = File.ReadAllText(file);
            var clean = StripCssComments(raw);
            var withoutUrls = CssUrlRegex().Replace(clean, string.Empty);

            foreach (Match match in CssCustomPropDeclarationRegex().Matches(withoutUrls))
            {
                var prop = match.Groups[1].Value;
                if (!prop.StartsWith("--bzs-", StringComparison.Ordinal))
                {
                    nonBzsProps.Add($"{rel}: {prop}");
                }
            }

            foreach (Match match in CssClassSelectorRegex().Matches(withoutUrls))
            {
                var selector = "." + match.Groups[1].Value;
                if (!selector.StartsWith(".bzs-", StringComparison.Ordinal)
                    && !CssClassAllowlist.Contains(selector))
                {
                    nonBzsClasses.Add($"{rel}: {selector}");
                }
            }

            foreach (Match match in CssGlobalResetRegex().Matches(clean))
            {
                globalResets.Add($"{rel}: {match.Value.Trim()}");
            }

            if (rel.StartsWith("src/Bzs.Blazor/", StringComparison.OrdinalIgnoreCase)
                && rel.EndsWith(".razor.css", StringComparison.OrdinalIgnoreCase)
                && !CoreRawColorAllowlist.Contains(rel))
            {
                foreach (Match match in CssRawColorLiteralRegex().Matches(withoutUrls))
                {
                    coreRawColors.Add($"{rel}: {match.Value}");
                }
            }
        }

        Assert.True(nonBzsProps.Count == 0, $"Non --bzs- CSS custom properties found:{Environment.NewLine}{string.Join(Environment.NewLine, nonBzsProps)}");
        Assert.True(nonBzsClasses.Count == 0, $"Non .bzs- CSS classes found:{Environment.NewLine}{string.Join(Environment.NewLine, nonBzsClasses)}");
        Assert.True(globalResets.Count == 0, $"Global CSS reset selectors found:{Environment.NewLine}{string.Join(Environment.NewLine, globalResets)}");
        Assert.True(coreRawColors.Count == 0, $"Raw hex/rgb color literals in core .razor.css:{Environment.NewLine}{string.Join(Environment.NewLine, coreRawColors)}");
    }

    [Fact]
    public void SrcHasNoNodeOrCssPreprocessorBuildFiles()
    {
        var forbidden = new[] { "package.json", "*.scss", "*.sass", "tailwind.config.*", "postcss.config.*" };
        var found = forbidden
            .SelectMany(EnumerateSrcFiles)
            .Select(RelativePath)
            .ToArray();

        Assert.True(
            found.Length == 0,
            $"No Node/Sass/Tailwind/PostCSS build files allowed under src/: {string.Join(", ", found)}");
    }

    [Fact]
    public void JsModulesAreColocatedOrSharedUnderWwwrootOrInternal()
    {
        var violations = new List<string>();
        foreach (var jsFile in EnumerateSrcFiles("*.js"))
        {
            var rel = RelativePath(jsFile);
            if (rel.EndsWith(".razor.js", StringComparison.OrdinalIgnoreCase))
            {
                var matchingRazor = jsFile[..^3];
                if (!File.Exists(matchingRazor))
                {
                    violations.Add($"Orphan .razor.js without matching .razor: {rel}");
                }

                continue;
            }

            var isSharedAsset = rel.Contains("/wwwroot/", StringComparison.OrdinalIgnoreCase)
                || rel.Contains("/Internal/", StringComparison.OrdinalIgnoreCase);

            if (!isSharedAsset)
            {
                violations.Add($"JS file must be colocated (.razor.js) or live under wwwroot/ or Internal/: {rel}");
            }
        }

        Assert.True(
            violations.Count == 0,
            string.Join(Environment.NewLine, violations));
    }

    [Fact]
    public void JsInteropComponentsImplementIAsyncDisposable()
    {
        var assemblies = new[] { typeof(BzsComponentBase).Assembly, typeof(Effects.BzsHalo).Assembly };
        var interopTypeNames = new HashSet<string>(StringComparer.Ordinal)
        {
            "IJSObjectReference",
            "BzsJsModule",
            "BzsAnchoredOverlaySession",
        };

        var violations = new List<string>();
        foreach (var type in assemblies.SelectMany(a => a.GetExportedTypes()))
        {
            if (type.IsAbstract || !typeof(IComponent).IsAssignableFrom(type))
            {
                continue;
            }

            var hasPersistentJsField = type
                .GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Any(field =>
                {
                    var fieldType = field.FieldType;
                    if (interopTypeNames.Contains(fieldType.Name))
                    {
                        return true;
                    }

                    return fieldType.IsGenericType
                        && fieldType.GetGenericTypeDefinition() == typeof(Task<>)
                        && interopTypeNames.Contains(fieldType.GetGenericArguments()[0].Name);
                });

            if (hasPersistentJsField && !typeof(IAsyncDisposable).IsAssignableFrom(type))
            {
                violations.Add(type.FullName ?? type.Name);
            }
        }

        Assert.True(
            violations.Count == 0,
            $"Components holding JS interop fields must implement IAsyncDisposable: {string.Join(", ", violations)}");
    }

    [Fact]
    public void WebAssemblyHostHasNoServerBoundariesOrHttpContextUsage()
    {
        var wasmDir = Path.Combine(RepoRoot, "site", "Bzs.Blazor.Site.WebAssembly");
        var files = Directory.EnumerateFiles(wasmDir, "*.*", SearchOption.AllDirectories)
            .Where(path =>
            {
                var rel = RelativePath(path);
                return !rel.Contains("/bin/", StringComparison.OrdinalIgnoreCase)
                    && !rel.Contains("/obj/", StringComparison.OrdinalIgnoreCase)
                    && !rel.EndsWith(".md", StringComparison.OrdinalIgnoreCase);
            });

        var violations = new List<string>();
        foreach (var file in files)
        {
            var text = File.ReadAllText(file);
            var rel = RelativePath(file);
            if (text.Contains("HttpContext", StringComparison.Ordinal))
            {
                violations.Add($"{rel}: references HttpContext");
            }

            if (text.Contains("Bzs.Blazor.Site.csproj", StringComparison.OrdinalIgnoreCase)
                || text.Contains("Bzs.Blazor.Site.AppHost.csproj", StringComparison.OrdinalIgnoreCase))
            {
                violations.Add($"{rel}: references server host project");
            }
        }

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    [Fact]
    public void GitHubPagesScriptPreservesBasePathFallbackAndNoJekyll()
    {
        var scriptPath = Path.Combine(RepoRoot, "scripts", "prepare-github-pages.ps1");
        var text = File.ReadAllText(scriptPath);

        Assert.Contains("'/Bzs.Blazor/'", text, StringComparison.Ordinal);
        Assert.Contains("'404.html'", text, StringComparison.Ordinal);
        Assert.Contains("'.nojekyll'", text, StringComparison.Ordinal);
    }

    [Fact]
    public void SrcJsRelativeImportsResolveUnderBlazorWebRoot()
    {
        var packages = new[] { "src/Bzs.Blazor", "src/Bzs.Blazor.Effects" };
        var violations = new List<string>();

        foreach (var pkg in packages)
        {
            var pkgRoot = Path.Combine(RepoRoot, pkg.Replace('/', Path.DirectorySeparatorChar));
            var wwwroot = Path.Combine(pkgRoot, "wwwroot");

            foreach (var jsFile in Directory.EnumerateFiles(pkgRoot, "*.js", SearchOption.AllDirectories))
            {
                var rel = RelativePath(jsFile);
                if (rel.Contains("/bin/", StringComparison.OrdinalIgnoreCase)
                    || rel.Contains("/obj/", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                // Map source path to Blazor RCL static-web-asset virtual path (wwwroot/ is flattened).
                var virtualPath = rel.StartsWith(pkg + "/wwwroot/", StringComparison.OrdinalIgnoreCase)
                    ? rel[(pkg.Length + "/wwwroot/".Length)..]
                    : rel[(pkg.Length + 1)..];
                var virtualDir = Path.GetDirectoryName(virtualPath)?.Replace('\\', '/') ?? string.Empty;

                var text = File.ReadAllText(jsFile);
                foreach (Match match in JsRelativeImportRegex().Matches(text))
                {
                    var spec = match.Groups[1].Value;
                    var combined = string.IsNullOrEmpty(virtualDir) ? spec : $"{virtualDir}/{spec}";
                    var normalized = NormalizePosixPath(combined);
                    if (normalized is null)
                    {
                        violations.Add($"{rel}: relative import '{spec}' escapes package web root");
                        continue;
                    }

                    var candidateDirect = Path.Combine(pkgRoot, normalized.Replace('/', Path.DirectorySeparatorChar));
                    var candidateWwwroot = Path.Combine(wwwroot, normalized.Replace('/', Path.DirectorySeparatorChar));
                    if (!File.Exists(candidateDirect) && !File.Exists(candidateWwwroot))
                    {
                        violations.Add($"{rel}: relative import '{spec}' does not resolve to {normalized}");
                    }
                }
            }
        }

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    [Fact]
    public void SrcComponentsUseStringLocalizerNotDirectResourceManager()
    {
        var violations = EnumerateSrcFiles("*.cs")
            .Where(file => DirectResourceManagerRegex().IsMatch(File.ReadAllText(file)))
            .Select(RelativePath)
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.True(
            violations.Length == 0,
            $"Use injected IStringLocalizer<T> instead of direct new ResourceManager(...): {string.Join(", ", violations)}");
    }

    [Fact]
    public void SrcComponentsDoNotBranchOnRendererInfoName()
    {
        var violations = EnumerateSrcFiles("*.cs")
            .Where(file => RendererInfoNameRegex().IsMatch(File.ReadAllText(file)))
            .Select(RelativePath)
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.True(
            violations.Length == 0,
            $"Do not branch on RendererInfo.Name string literals (breaks bUnit/non-standard hosts): {string.Join(", ", violations)}");
    }

    private static string? NormalizePosixPath(string path)
    {
        var stack = new List<string>();
        foreach (var part in path.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            if (part == ".")
            {
                continue;
            }

            if (part == "..")
            {
                if (stack.Count == 0)
                {
                    return null;
                }

                stack.RemoveAt(stack.Count - 1);
            }
            else
            {
                stack.Add(part);
            }
        }

        return string.Join('/', stack);
    }

    private static bool DerivesFromGenericDefinition(Type type, Type genericDefinition)
    {
        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (current.IsGenericType && current.GetGenericTypeDefinition() == genericDefinition)
            {
                return true;
            }
        }

        return false;
    }

    private static IEnumerable<string> EnumerateSrcFiles(string pattern)
    {
        var srcDir = Path.Combine(RepoRoot, "src");
        return Directory.EnumerateFiles(srcDir, pattern, SearchOption.AllDirectories)
            .Where(path =>
            {
                var normalized = path.Replace('\\', '/');
                return !normalized.Contains("/bin/", StringComparison.OrdinalIgnoreCase)
                    && !normalized.Contains("/obj/", StringComparison.OrdinalIgnoreCase);
            });
    }

    private static string StripCssComments(string css) =>
        CssCommentRegex().Replace(css, string.Empty);

    private static string RelativePath(string fullPath) =>
        Path.GetRelativePath(RepoRoot, fullPath).Replace('\\', '/');

    private static string LocateRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Bzs.Blazor.slnx")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate the Bzs.Blazor repository root.");
    }

    [GeneratedRegex(@"/\*[\s\S]*?\*/", RegexOptions.CultureInvariant)]
    private static partial Regex CssCommentRegex();

    [GeneratedRegex(@"url\([^)]*\)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex CssUrlRegex();

    [GeneratedRegex(@"(?<![a-zA-Z0-9_-])(--[a-zA-Z0-9_-]+)\s*:", RegexOptions.CultureInvariant)]
    private static partial Regex CssCustomPropDeclarationRegex();

    [GeneratedRegex(@"(?<![0-9a-zA-Z_-])\.([a-zA-Z_][a-zA-Z0-9_-]*)", RegexOptions.CultureInvariant)]
    private static partial Regex CssClassSelectorRegex();

    [GeneratedRegex(@"(?m)^\s*(\*|html|body)\s*[\{,]", RegexOptions.CultureInvariant)]
    private static partial Regex CssGlobalResetRegex();

    [GeneratedRegex(@"#[0-9a-fA-F]{3,8}\b|\brgba?\s*\(", RegexOptions.CultureInvariant)]
    private static partial Regex CssRawColorLiteralRegex();

    [GeneratedRegex(@"\bimport\s+(?:[\s\S]*?\s+from\s+)?['""](\.[^'""]+)['""]", RegexOptions.CultureInvariant)]
    private static partial Regex JsRelativeImportRegex();

    [GeneratedRegex(@"\bnew\s+(?:System\.Resources\.)?ResourceManager\b", RegexOptions.CultureInvariant)]
    private static partial Regex DirectResourceManagerRegex();

    [GeneratedRegex(@"\bRendererInfo\.Name\b", RegexOptions.CultureInvariant)]
    private static partial Regex RendererInfoNameRegex();
}
