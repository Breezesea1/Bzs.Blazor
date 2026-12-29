using Microsoft.Extensions.Logging;

namespace Bzs.Blazor;

/// <summary>
/// Cascades semantic theme state and applies built-in or nonce-protected custom tokens.
/// </summary>
/// <remarks>
/// Nesting a provider inside another provider is supported but intentionally isolating: the
/// inner provider re-pins the subtree's <c>data-bzs-theme</c> scope, so outer theme mode and
/// density changes no longer reach that subtree. A development warning is logged when nesting
/// is detected because the freeze is usually accidental.
/// </remarks>
public sealed partial class BzsThemeProvider : BzsComponentBase, IAsyncDisposable
{
    private readonly string _scopeId = Guid.NewGuid().ToString("N");
    private BzsThemeContext _context = BzsThemeContext.Default;
    private BzsThemeProviderInterop? _interop;
    private DotNetObjectReference<BzsThemeProvider>? _dotNetReference;
    private ElementReference _rootElement;
    private bool _systemObserverEnabled;
    private bool _systemPrefersDark;
    private bool _nestingWarningLogged;
    private bool _disposed;
    private string? _customThemeCss;

    /// <summary>
    /// Inherit from the enclosing context and override only these choices. Use
    /// <see cref="BzsThemeScope"/> for individual Razor parameters.
    /// </summary>
    [Parameter] public BzsThemeOverrides? Overrides { get; set; }

    /// <summary>Gets or sets the semantic theme. The built-in theme is used by default.</summary>
    [Parameter]
    public BzsTheme Theme { get; set; } = BzsThemes.Default;

    /// <summary>Gets or sets the consumer-controlled requested theme mode.</summary>
    [Parameter]
    public BzsThemeMode Mode { get; set; } = BzsThemeMode.Light;

    /// <summary>Gets or sets the callback raised when a descendant requests a mode change.</summary>
    [Parameter]
    public EventCallback<BzsThemeMode> ModeChanged { get; set; }

    /// <summary>Gets or sets the consumer-controlled visual density.</summary>
    [Parameter]
    public BzsDensity Density { get; set; } = BzsDensity.Auto;

    /// <summary>Gets or sets the callback raised when a descendant requests a density change.</summary>
    [Parameter]
    public EventCallback<BzsDensity> DensityChanged { get; set; }

    /// <summary>Material inherited by controls in this provider.</summary>
    [Parameter] public BzsMaterial Material { get; set; } = BzsMaterial.Glass;

    /// <summary>Preferred glass rendering detail.</summary>
    [Parameter] public BzsGlassQuality GlassQuality { get; set; } = BzsGlassQuality.Advanced;

    /// <summary>Interaction feedback preference.</summary>
    [Parameter] public BzsMotion Motion { get; set; } = BzsMotion.Smooth;

    /// <summary>Gets or sets the CSP nonce required for a runtime custom theme.</summary>
    [Parameter]
    public string? CspNonce { get; set; }

    /// <summary>Gets or sets the content that receives the theme context and CSS variables.</summary>
    [Parameter]
    [EditorRequired]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>Gets the theme context cascaded by an ancestor provider when this provider is nested.</summary>
    [CascadingParameter]
    public BzsThemeContext? CascadedContext { get; set; }

    private BzsThemeContext Parent => CascadedContext ?? BzsThemeContext.Default;
    private bool ObserveSystem => (Overrides is null ? Mode : Overrides.Mode) == BzsThemeMode.System;
    private bool WritePalette => Overrides is null || Overrides.Mode is not null || Overrides.Configure is not null;
    private string? EffectiveModeName => WritePalette ? BzsAppearanceNames.Name(_context.EffectiveMode) : null;
    private string? DensityName => !WritePalette && Overrides is { Density: null } ? null : BzsAppearanceNames.Name(_context.Density);

    private IReadOnlyDictionary<string, object> RootAttributes => BuildAttributes("bzs-theme-provider");

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        if (CascadedContext is not null && Overrides is null && !_nestingWarningLogged)
        {
            _nestingWarningLogged = true;
            LoggerFactory.CreateLogger<BzsThemeProvider>().LogWarning(
                "A nested BzsThemeProvider isolates this subtree. Use BzsThemeScope to inherit unspecified choices.");
        }

        RebuildContext();
    }

    private void RebuildContext()
    {
        var local = Overrides;
        var theme = local is null ? Theme : local.Configure is null ? Parent.Theme : local.Configure(Parent.Theme);
        ArgumentNullException.ThrowIfNull(theme);
        var mode = local is null ? Mode : local.Mode ?? Parent.Mode;
        var density = local is null ? Density : local.Density ?? Parent.Density;
        BzsThemeContext.ValidateMode(mode);
        BzsThemeContext.ValidateDensity(density);
        var effective = local is { Mode: null } ? Parent.EffectiveMode :
            mode != BzsThemeMode.System ? mode : _systemPrefersDark ? BzsThemeMode.Dark : BzsThemeMode.Light;
        var nonce = CspNonce ?? (local is null ? null : Parent.Nonce);
        var custom = theme != BzsThemes.Default;
        var externalThemeSelectors = custom ? null : local switch
        {
            null => GetExternalThemeSelectors(),
            { Configure: null } => Parent.ExternalThemeSelectors,
            _ => null,
        };
        if (custom && WritePalette && string.IsNullOrWhiteSpace(nonce))
        {
            throw new InvalidOperationException(
                "BzsThemeProvider requires a non-empty CspNonce when rendering a runtime custom theme.");
        }

        _customThemeCss = custom && WritePalette ? BzsThemeCssBuilder.Build(_scopeId, theme) : null;
        _context = new BzsThemeContext(
            theme, mode, effective, density, custom,
            local is null || ModeChanged.HasDelegate ? ModeChanged : Parent.ModeCallback,
            local is null || DensityChanged.HasDelegate ? DensityChanged : Parent.DensityCallback,
            local is null ? Material : local.Material ?? Parent.Material,
            local is null ? GlassQuality : local.GlassQuality ?? Parent.GlassQuality,
            local is null ? Motion : local.Motion ?? Parent.Motion,
            nonce,
            externalThemeSelectors);
    }

    private string? GetExternalThemeSelectors()
    {
        if (BuildAttributes().GetValueOrDefault("class") is not string classes)
        {
            return null;
        }

        // Carry selector identities separately from classes so consumer layout rules stay on their root.
        var names = classes.Split([' ', '\t', '\r', '\n', '\f'], StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', names.Select(static name => "." + name));
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        var shouldObserveSystemMode = ObserveSystem;
        if (!shouldObserveSystemMode && !_systemObserverEnabled)
        {
            return;
        }

        _interop ??= new BzsThemeProviderInterop(JS, LoggerFactory);
        _dotNetReference ??= DotNetObjectReference.Create(this);
        if (_systemObserverEnabled != shouldObserveSystemMode || firstRender)
        {
            try
            {
                var prefersDark = await _interop.SetSystemModeAsync(
                    _rootElement,
                    _dotNetReference,
                    shouldObserveSystemMode);
                _systemObserverEnabled = shouldObserveSystemMode;
                if (shouldObserveSystemMode && ApplySystemPreference(prefersDark))
                {
                    StateHasChanged();
                }
            }
            catch (Exception exception) when (BzsJsModule.IsTransientFailure(exception))
            {
            }
        }
    }

    /// <summary>Receives browser color-scheme changes while System mode is active.</summary>
    [JSInvokable]
    public async Task OnSystemPreferenceChanged(bool prefersDark)
    {
        if (_disposed || !ObserveSystem || _systemPrefersDark == prefersDark)
        {
            return;
        }

        if (ApplySystemPreference(prefersDark))
        {
            await InvokeAsync(StateHasChanged);
        }
    }

    private bool ApplySystemPreference(bool prefersDark)
    {
        if (_systemPrefersDark == prefersDark)
        {
            return false;
        }

        _systemPrefersDark = prefersDark;
        RebuildContext();
        return true;
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Exception? disposalException = null;
        if (_interop is not null)
        {
            try
            {
                await _interop.DisposeAsync(_rootElement);
            }
            catch (Exception exception)
            {
                disposalException = exception;
            }
        }

        try
        {
            _dotNetReference?.Dispose();
        }
        catch (Exception exception)
        {
            disposalException ??= exception;
        }
        _dotNetReference = null;

        if (disposalException is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(disposalException).Throw();
        }
    }
}
