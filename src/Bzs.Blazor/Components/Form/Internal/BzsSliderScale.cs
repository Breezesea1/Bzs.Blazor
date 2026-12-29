using System.Globalization;
using System.Resources;

namespace Bzs.Blazor;

internal readonly record struct BzsSliderScale(decimal Min, decimal Max, decimal Step)
{
    private static readonly ResourceManager Resources = new(
        "Bzs.Blazor.Localization.BzsSliderResources", typeof(BzsSliderScale).Assembly);

    internal void Validate()
    {
        if (Min >= Max || Step <= 0)
        {
            throw new InvalidOperationException("A slider requires Min < Max and a positive Step.");
        }
    }

    internal bool Contains(decimal value) => value >= Min && value <= Max && Remainder(value) == Remainder(Min);

    internal bool TryRead(string? text, out decimal value) =>
        decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && Contains(value);

    internal static string Native(decimal value) => value.ToString(CultureInfo.InvariantCulture);

    internal static string Display(decimal value) => value.ToString("G29", CultureInfo.CurrentCulture);

    internal static string Text(string key, params object[] values)
    {
        var template = Resources.GetString(key, CultureInfo.CurrentUICulture) ?? key;
        return values.Length == 0 ? template : string.Format(CultureInfo.CurrentCulture, template, values);
    }

    private decimal Remainder(decimal value)
    {
        var remainder = value % Step;
        return remainder < 0 ? remainder + Step : remainder;
    }
}
