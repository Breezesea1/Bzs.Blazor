using System.Text;

namespace Bzs.Blazor;

internal static class BzsThemeCssBuilder
{
    public static string Build(string scopeId, BzsTheme theme)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(scopeId);
        return BuildForSelector($"[data-bzs-theme-scope=\"{scopeId}\"]", theme);
    }

    internal static string BuildForSelector(string scopeSelector, BzsTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        if (theme.SpacingUnit is < 2 or > 8)
        {
            throw new ArgumentOutOfRangeException(nameof(theme.SpacingUnit), "Spacing unit must be between 2 and 8.");
        }

        ArgumentNullException.ThrowIfNull(theme.Glass);
        theme.Glass.Validate();
        var builder = new StringBuilder(2_048);
        AppendScheme(builder, scopeSelector, "light", theme.LightColors, theme.LightDepth, theme);
        AppendScheme(builder, scopeSelector, "dark", theme.DarkColors, theme.DarkDepth, theme);
        AppendAccessibilityOverrides(builder, scopeSelector);
        return builder.ToString();
    }

    private static void AppendScheme(
        StringBuilder builder,
        string scopeSelector,
        string mode,
        BzsThemeColors colors,
        BzsThemeDepth depth,
        BzsTheme theme)
    {
        AppendSelectors(builder, scopeSelector, $"[data-bzs-theme=\"{mode}\"]");
        builder.Append('{');

        ReadOnlySpan<decimal> steps = [.5m, 1m, 2m, 3m, 4m, 5m, 6m, 8m, 10m, 12m];
        for (var i = 0; i < steps.Length; i++)
        {
            Append(builder, $"space-{i + 1}", FormattableString.Invariant($"{theme.SpacingUnit * steps[i] / 16:0.#######}rem"));
        }

        Append(builder, "glass-opacity", FormattableString.Invariant($"{theme.Glass.Opacity}%"));
        Append(builder, "glass-blur", FormattableString.Invariant($"{theme.Glass.Blur}px"));
        Append(builder, "glass-saturation", FormattableString.Invariant($"{theme.Glass.Saturation}%"));
        Append(builder, "glass-intensity", FormattableString.Invariant($"{theme.Glass.Intensity}%"));
        Append(builder, "glass-radius", FormattableString.Invariant($"{theme.Glass.Radius}px"));
        Append(builder, "glass-refraction", FormattableString.Invariant($"{theme.Glass.Refraction}px"));
        Append(builder, "canvas", colors.Canvas);
        Append(builder, "surface", colors.Surface);
        Append(builder, "surface-raised", colors.SurfaceRaised);
        Append(builder, "surface-inset", colors.SurfaceInset);
        Append(builder, "surface-overlay", colors.SurfaceOverlay);
        Append(builder, "text", colors.Text);
        Append(builder, "text-muted", colors.TextMuted);
        Append(builder, "border", colors.Border);
        Append(builder, "border-subtle", colors.BorderSubtle);
        Append(builder, "focus-ring", colors.FocusRing);
        Append(builder, "primary", colors.Primary);
        Append(builder, "on-primary", colors.OnPrimary);
        Append(builder, "success", colors.Success);
        Append(builder, "warning", colors.Warning);
        Append(builder, "error", colors.Error);
        Append(builder, "info", colors.Info);
        Append(builder, "disabled-surface", colors.DisabledSurface);
        Append(builder, "disabled-text", colors.DisabledText);
        Append(builder, "scrim", colors.Scrim);
        Append(builder, "shadow-raised", depth.RaisedShadow);
        Append(builder, "shadow-inset", depth.InsetShadow);
        Append(builder, "shadow-focus", depth.FocusShadow);
        Append(builder, "shadow-elevated", depth.ElevatedShadow);
        Append(builder, "shadow-floating", depth.FloatingShadow);
        Append(builder, "shadow-modal", depth.ModalShadow);
        Append(builder, "success-text", colors.SuccessColors.Text);
        Append(builder, "success-fill", colors.SuccessColors.Fill);
        Append(builder, "success-edge", colors.SuccessColors.Edge);
        Append(builder, "success-hover", colors.SuccessColors.Hover);
        Append(builder, "warning-text", colors.WarningColors.Text);
        Append(builder, "warning-fill", colors.WarningColors.Fill);
        Append(builder, "warning-edge", colors.WarningColors.Edge);
        Append(builder, "warning-hover", colors.WarningColors.Hover);
        Append(builder, "error-text", colors.ErrorColors.Text);
        Append(builder, "error-fill", colors.ErrorColors.Fill);
        Append(builder, "error-edge", colors.ErrorColors.Edge);
        Append(builder, "error-hover", colors.ErrorColors.Hover);
        Append(builder, "info-text", colors.InfoColors.Text);
        Append(builder, "info-fill", colors.InfoColors.Fill);
        Append(builder, "info-edge", colors.InfoColors.Edge);
        Append(builder, "info-hover", colors.InfoColors.Hover);
        Append(builder, "radius-small", theme.Shape.SmallRadius);
        Append(builder, "radius-control", theme.Shape.ControlRadius);
        Append(builder, "radius-container", theme.Shape.ContainerRadius);
        Append(builder, "radius-floating", theme.Shape.FloatingRadius);
        Append(builder, "radius-modal", theme.Shape.ModalRadius);
        Append(builder, "border-width", theme.Shape.BorderWidth);
        Append(builder, "font-family", theme.Typography.FontFamily);
        Append(builder, "font-size", theme.Typography.FontSize);
        Append(builder, "font-size-small", theme.Typography.SmallFontSize);
        Append(builder, "line-height", theme.Typography.LineHeight);
        Append(builder, "font-weight-regular", theme.Typography.FontWeightRegular);
        Append(builder, "font-weight-medium", theme.Typography.FontWeightMedium);
        Append(builder, "font-weight-semibold", theme.Typography.FontWeightSemibold);
        Append(builder, "font-weight-bold", theme.Typography.FontWeightBold);
        Append(builder, "motion-fast", theme.Motion.FastDuration);
        Append(builder, "motion-normal", theme.Motion.NormalDuration);
        Append(builder, "motion-slow", theme.Motion.SlowDuration);
        Append(builder, "motion-easing", theme.Motion.Easing);
        builder.Append('}');
    }

    private static void Append(StringBuilder builder, string name, string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException($"Theme token '{name}' cannot be empty.");
        }

        if (value.IndexOfAny([';', '{', '}', '<', '>', '@', '!', '\r', '\n']) >= 0
            || value.Any(char.IsControl)
            || value.Contains('\\')
            || value.Contains("url(", StringComparison.OrdinalIgnoreCase)
            || value.Contains("expression(", StringComparison.OrdinalIgnoreCase)
            || !HasBalancedCssValueSyntax(value))
        {
            throw new InvalidOperationException(
                $"Theme token '{name}' contains CSS syntax that is not allowed in a semantic token value.");
        }

        builder.Append("--bzs-")
            .Append(name)
            .Append(':')
            .Append(value.Trim())
            .Append(';');
    }

    private static bool HasBalancedCssValueSyntax(string value)
    {
        var parentheses = 0;
        var quote = '\0';
        var escaped = false;

        for (var index = 0; index < value.Length; index++)
        {
            var current = value[index];
            var next = index + 1 < value.Length ? value[index + 1] : '\0';
            if (current == '/' && next == '*' || current == '*' && next == '/')
            {
                return false;
            }

            if (quote != '\0')
            {
                if (escaped)
                {
                    escaped = false;
                }
                else if (current == '\\')
                {
                    escaped = true;
                }
                else if (current == quote)
                {
                    quote = '\0';
                }

                continue;
            }

            if (current is '\'' or '"')
            {
                quote = current;
            }
            else if (current == '(')
            {
                parentheses++;
            }
            else if (current == ')')
            {
                if (parentheses == 0)
                {
                    return false;
                }

                parentheses--;
            }
        }

        return quote == '\0' && parentheses == 0 && !escaped;
    }

    private static void AppendAccessibilityOverrides(StringBuilder builder, string scopeSelector)
    {
        builder.Append("@media (prefers-reduced-motion:reduce){");
        AppendSelectors(builder, scopeSelector, "[data-bzs-theme]");
        builder.Append("{--bzs-motion-fast:0ms;--bzs-motion-normal:0ms;--bzs-motion-slow:0ms;}}")
            .Append("@media (forced-colors:active){");
        AppendSelectors(builder, scopeSelector, "[data-bzs-theme]");
        builder.Append("{--bzs-border:CanvasText;--bzs-border-subtle:CanvasText;--bzs-focus-ring:Highlight;")
            .Append("--bzs-shadow-raised:none;")
            .Append("--bzs-shadow-inset:none;--bzs-shadow-elevated:none;--bzs-shadow-floating:none;--bzs-shadow-modal:none;--bzs-shadow-focus:0 0 0 2px Highlight;}}");
    }

    private static void AppendSelectors(StringBuilder builder, string scopeSelector, string modeSelector)
    {
        // An explicit theme class on a scope takes precedence over an inherited class.
        builder.Append(":where([data-bzs-theme-inherits~='").Append(scopeSelector).Append("'])")
            .Append(modeSelector).Append(',')
            .Append(scopeSelector).Append(modeSelector);
    }
}
